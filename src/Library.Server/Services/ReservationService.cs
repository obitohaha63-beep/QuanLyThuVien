using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Server.Services;

/// <summary>Owns reservation eligibility, FIFO copy holds, pickup, and cancellation.</summary>
public sealed class ReservationService(LibraryDbContext db, IBorrowService borrowing,
    IBusinessClock clock) : IReservationService
{
    /// <summary>Adds an eligible reader to the waiting queue for a book.</summary>
    public async Task<int> PlaceReservationAsync(string readerId, int bookId)
    {
        await ExpireReservationsAsync();
        await borrowing.CheckWebRequestEligibilityAsync(readerId);
        if (!await db.Books.AnyAsync(book => book.Id == bookId && book.Active))
            throw new BusinessException("NOT_FOUND", "Không tìm thấy đầu sách đang phục vụ.");
        if (await db.Copies.AnyAsync(copy => copy.BookId == bookId && copy.Status == "AVAILABLE"))
            throw new BusinessException("BOOK_AVAILABLE", "Sách vẫn còn bản sẵn sàng. Hãy gửi yêu cầu mượn.");
        if (await db.Reservations.AnyAsync(reservation => reservation.ReaderId == readerId
                && reservation.BookId == bookId
                && (reservation.Status == "WAITING" || reservation.Status == "READY")))
            throw new BusinessException("RESERVATION_EXISTS", "Bạn đã có yêu cầu đặt trước đang hiệu lực cho sách này.");
        if (await db.LoanItems.AnyAsync(item => item.Loan.ReaderId == readerId
                && item.BookCopy.BookId == bookId && item.Status == "ON_LOAN"))
            throw new BusinessException("ALREADY_BORROWED", "Bạn đang mượn một bản của đầu sách này.");

        var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
        var activeReservations = await db.Reservations.CountAsync(reservation => reservation.ReaderId == readerId
            && (reservation.Status == "WAITING" || reservation.Status == "READY"));
        if (activeReservations >= policy.ReservationLimit)
            throw new BusinessException("RESERVATION_LIMIT", $"Mỗi độc giả được đặt trước tối đa {policy.ReservationLimit} đầu sách.");

        var reader = await db.Readers.SingleOrDefaultAsync(profile => profile.AccountId == readerId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        var reservation = Reservation.Create(reader.Id, bookId);
        reservation.ReaderId = readerId;
        reservation.CreatedAt = clock.UtcNow;
        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();
        return reservation.Id;
    }

    /// <summary>Places a reservation using the reader profile GUID in the Web flow.</summary>
    public async Task<OperationResult> PlaceReservationAsync(Guid readerProfileId, int bookId)
    {
        try
        {
            var readerId = await db.Readers.Where(profile => profile.Id == readerProfileId)
                .Select(profile => profile.AccountId).SingleOrDefaultAsync()
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
            var reservationId = await PlaceReservationAsync(readerId, bookId);
            return OperationResult.Succeeded("Đã đặt trước sách.") with { EntityId = reservationId };
        }
        catch (BusinessException exception)
        {
            return OperationResult.Fail(exception.Code, exception.Message);
        }
    }

    /// <summary>Returns reservation rows and reader names for a reader or staff queue.</summary>
    public async Task<List<ReservationDto>> GetReservationsAsync(string? readerId)
    {
        await ExpireReservationsAsync();
        var query = db.Reservations.AsNoTracking().Include(reservation => reservation.Book)
            .Include(reservation => reservation.BookCopy).AsQueryable();
        if (!string.IsNullOrWhiteSpace(readerId)) query = query.Where(reservation => reservation.ReaderId == readerId);
        var rows = await query.OrderBy(reservation => reservation.CreatedAt).Take(500)
            .Select(reservation => new ReservationDto(reservation.Id, reservation.ReaderId, "",
                reservation.BookId, reservation.Book.Title,
                reservation.BookCopy == null ? null : reservation.BookCopy.Code,
                reservation.CreatedAt, reservation.ReadyUntil, reservation.Status)).ToListAsync();
        var readerIds = rows.Select(row => row.ReaderId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => readerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName);
        return rows.Select(row => row with { ReaderName = names.GetValueOrDefault(row.ReaderId, "") }).ToList();
    }

    /// <summary>Assigns the first available copy to a waiting reservation.</summary>
    public async Task MarkReadyAsync(int reservationId)
    {
        await ExpireReservationsAsync();
        var reservation = await db.Reservations.SingleOrDefaultAsync(row => row.Id == reservationId && row.Status == "WAITING")
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy yêu cầu đang chờ.");
        var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
        var copy = await db.Copies.Where(row => row.BookId == reservation.BookId && row.Status == "AVAILABLE")
            .OrderBy(row => row.Code).FirstOrDefaultAsync()
            ?? throw new BusinessException("NO_AVAILABLE_COPY", "Chưa có bản sao sẵn sàng để giữ.");
        reservation.SetReady(copy.Id, clock.UtcNow.AddHours(policy.HoldHours));
        copy.HoldForRequest();
        await db.SaveChangesAsync();
    }

    /// <summary>Confirms pickup and creates the official circulation loan.</summary>
    public async Task<int> MarkPickedUpAsync(int reservationId, string staffId)
    {
        var reservation = await db.Reservations.Include(row => row.BookCopy)
            .SingleOrDefaultAsync(row => row.Id == reservationId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy yêu cầu đặt trước.");
        if (reservation.BookCopy == null || reservation.Status != "READY" || reservation.ReadyUntil <= clock.UtcNow)
            throw new BusinessException("RESERVATION_NOT_READY", "Yêu cầu chưa được giữ hoặc đã hết hạn.");
        return await borrowing.BorrowAsync(new BorrowRequest(reservation.ReaderId,
            [reservation.BookCopy.Code], Guid.NewGuid()), staffId, reservationId: reservationId);
    }

    /// <summary>Confirms pickup using a staff profile GUID from the Desktop flow.</summary>
    public async Task<int> MarkPickedUpAsync(int reservationId, Guid staffProfileId)
    {
        var staffId = await db.StaffProfiles.Where(profile => profile.Id == staffProfileId)
            .Select(profile => profile.AccountId).SingleOrDefaultAsync()
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ nhân viên.");
        return await MarkPickedUpAsync(reservationId, staffId);
    }

    /// <summary>Cancels a reader-owned reservation or one selected by authorized staff.</summary>
    public async Task CancelReservationAsync(int reservationId, string? readerId = null)
    {
        await ExpireReservationsAsync();
        var query = db.Reservations.Include(row => row.BookCopy).Where(row => row.Id == reservationId
            && (row.Status == "WAITING" || row.Status == "READY"));
        if (readerId != null) query = query.Where(row => row.ReaderId == readerId);
        var reservation = await query.SingleOrDefaultAsync()
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy yêu cầu đặt trước đang hiệu lực.");
        reservation.Status = "CANCELLED";
        if (reservation.BookCopy?.Status == "ON_HOLD")
        {
            reservation.BookCopy.MarkAvailable();
            await HoldNextReservationAsync(reservation.BookId, reservation.BookCopy.Id);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Expires unclaimed holds and assigns a released copy to the next reader in line.</summary>
    private async Task ExpireReservationsAsync()
    {
        var expired = await db.Reservations.Include(row => row.BookCopy)
            .Where(row => row.Status == "READY" && row.ReadyUntil <= clock.UtcNow).ToListAsync();
        foreach (var reservation in expired)
        {
            reservation.Status = "EXPIRED";
            if (reservation.BookCopy?.Status == "ON_HOLD")
            {
                reservation.BookCopy.MarkAvailable();
                await HoldNextReservationAsync(reservation.BookId, reservation.BookCopy.Id);
            }
        }
        if (expired.Count > 0) await db.SaveChangesAsync();
    }

    /// <summary>Transfers a released copy to the oldest waiting reservation for its book.</summary>
    private async Task HoldNextReservationAsync(int bookId, int copyId)
    {
        var next = await db.Reservations.Where(row => row.BookId == bookId && row.Status == "WAITING")
            .OrderBy(row => row.CreatedAt).ThenBy(row => row.Id).FirstOrDefaultAsync();
        var copy = await db.Copies.FindAsync(copyId);
        if (next == null || copy?.Status != "AVAILABLE") return;
        var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
        next.SetReady(copy.Id, clock.UtcNow.AddHours(policy.HoldHours));
        copy.HoldForRequest();
    }
}
