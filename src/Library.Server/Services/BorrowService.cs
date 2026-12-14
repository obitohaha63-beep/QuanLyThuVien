using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
using BorrowRequestEntity = Library.Core.Domain.BorrowRequest;

namespace Library.Server.Services;

/// <summary>Implements borrowing, returns, renewals, and loan history for Web and WinForms.</summary>
public class BorrowService(LibraryDbContext db, IBusinessClock clock) : IBorrowService
{
    /// <summary>Checks eligibility and creates the official loan in one database transaction.</summary>
    public async Task<int> BorrowAsync(BorrowRequest request, string staffId, int? webRequestId = null, int? reservationId = null)
    {
        var codes = LoanRules.NormalizeCodes(request.CopyCodes);
        if (request.RequestKey == Guid.Empty)
            throw new BusinessException("REQUEST_KEY", "Thiếu mã xác nhận giao dịch.");
        var fingerprint = Convert.ToHexString(SHA256.HashData(
            Encoding.UTF8.GetBytes(request.ReaderId + ":" + string.Join(",", codes))));
        var previous = await db.Loans.AsNoTracking()
            .SingleOrDefaultAsync(row => row.StaffId == staffId && row.RequestKey == request.RequestKey);
        if (previous != null)
        {
            if (previous.RequestFingerprint != fingerprint)
                throw new BusinessException("REQUEST_REUSED", "Mã xác nhận đã dùng cho nội dung khác.");
            return previous.Id;
        }

        var readerAccount = await db.Users.FindAsync(request.ReaderId);
        var readerRole = await db.Roles.SingleAsync(row => row.Name == Roles.Reader);
        if (!await db.UserRoles.AnyAsync(row => row.UserId == request.ReaderId && row.RoleId == readerRole.Id))
            throw new BusinessException("FORBIDDEN", "Chức năng này dành cho độc giả.");
        var policy = await db.PolicyVersions.OrderByDescending(row => row.Id).FirstAsync();
        await CheckReaderAccountAsync(readerAccount, request.ReaderId);
        var readerProfile = await db.GetReaderProfileAsync(request.ReaderId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        var staffProfile = await db.GetStaffProfileAsync(staffId)
            ?? throw new BusinessException("STAFF_PROFILE", "Tài khoản thủ thư chưa có hồ sơ nhân viên.");
        var activeLoans = db.LoanItems.Where(row => row.Loan.ReaderId == request.ReaderId && row.Status == "ON_LOAN");
        var eligibility = readerProfile.CanBorrow(policy,
            await db.HasUnpaidFeeAsync(readerProfile.Id),
            await db.HasUnpaidFineAsync(readerProfile.Id),
            await activeLoans.CountAsync() + codes.Length,
            hasOverdueLoan: false,
            clock.Today);
        if (eligibility != System.ComponentModel.DataAnnotations.ValidationResult.Success)
            throw new BusinessException("READER_INELIGIBLE", eligibility.ErrorMessage ?? "Độc giả chưa đủ điều kiện mượn.");
        if (await activeLoans.AnyAsync(row => row.DueDate < clock.Today) && policy.BlockIfOverdue)
            throw new BusinessException("OVERDUE", "Độc giả còn sách quá hạn chưa trả.");

        if (webRequestId.HasValue && reservationId.HasValue)
            throw new BusinessException("BORROW_SOURCE", "Chỉ xác nhận một loại yêu cầu trong mỗi phiếu mượn.");
        var copies = await db.Copies.Include(copy => copy.Book)
            .Where(copy => codes.Contains(copy.Code)).ToListAsync();
        if (copies.Count != codes.Length)
            throw new BusinessException("COPY_UNAVAILABLE", "Có bản sao không tồn tại, ngừng phục vụ hoặc đang được mượn.");

        BorrowRequestEntity? webRequest = null;
        Reservation? reservation = null;
        if (webRequestId.HasValue)
        {
            webRequest = await db.BorrowRequests.Include(row => row.BookCopy)
                .SingleOrDefaultAsync(row => row.Id == webRequestId.Value);
            if (webRequest == null || webRequest.ReaderId != request.ReaderId || webRequest.Status != "PENDING"
                || webRequest.ExpiresAt <= clock.UtcNow || codes.Length != 1 || webRequest.BookCopy.Code != codes[0])
                throw new BusinessException("BORROW_REQUEST", "Yêu cầu mượn không còn hiệu lực hoặc không khớp bản sao.");
        }
        if (reservationId.HasValue)
        {
            reservation = await db.Reservations.Include(row => row.BookCopy)
                .SingleOrDefaultAsync(row => row.Id == reservationId.Value);
            if (reservation == null || reservation.ReaderId != request.ReaderId || reservation.Status != "READY"
                || reservation.ReadyUntil <= clock.UtcNow || reservation.BookCopy == null || codes.Length != 1
                || reservation.BookCopy.Code != codes[0])
                throw new BusinessException("RESERVATION", "Sách đặt trước không còn sẵn sàng để nhận.");
        }

        if (copies.Any(copy => !copy.Book.Active
                || (copy.Status != "AVAILABLE"
                    && !(webRequest != null && copy.Id == webRequest.BookCopyId && copy.Status == "ON_HOLD")
                    && !(reservation != null && copy.Id == reservation.BookCopyId && copy.Status == "ON_HOLD"))))
            throw new BusinessException("COPY_UNAVAILABLE", "Có bản sao không tồn tại, ngừng phục vụ hoặc đang được mượn.");

        // Sequence 3.6.11 starts its transaction only after the preflight checks pass.
        await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);

        // EF Core updates each row to its current value to hold a write lock until this transaction commits.
        await db.Readers.Where(profile => profile.Id == readerProfile.Id)
            .ExecuteUpdateAsync(update => update.SetProperty(profile => profile.Active, profile => profile.Active));
        await db.Entry(readerProfile).ReloadAsync();
        if (readerAccount != null) await db.Entry(readerAccount).ReloadAsync();

        // A repeated confirmation waits for the first request, then returns the already-created loan.
        previous = await db.Loans.AsNoTracking()
            .SingleOrDefaultAsync(row => row.StaffId == staffId && row.RequestKey == request.RequestKey);
        if (previous != null)
        {
            if (previous.RequestFingerprint != fingerprint)
                throw new BusinessException("REQUEST_REUSED", "Mã xác nhận đã dùng cho nội dung khác.");
            await transaction.CommitAsync();
            return previous.Id;
        }

        // Lock copies in a stable order so concurrent staff requests cannot borrow the same copy.
        foreach (var copy in copies.OrderBy(row => row.Id))
        {
            await db.Copies.Where(row => row.Id == copy.Id)
                .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, row => row.Status));
            await db.Entry(copy).ReloadAsync();
            await db.Entry(copy.Book).ReloadAsync();
        }
        if (webRequest != null)
        {
            await db.Entry(webRequest).ReloadAsync();
            await db.Entry(webRequest.BookCopy).ReloadAsync();
        }
        if (reservation != null)
        {
            await db.Entry(reservation).ReloadAsync();
            if (reservation.BookCopy != null) await db.Entry(reservation.BookCopy).ReloadAsync();
        }

        await CheckReaderAccountAsync(readerAccount, request.ReaderId);
        policy = await db.PolicyVersions.OrderByDescending(row => row.Id).FirstAsync();
        var hasUnpaidFee = await db.HasUnpaidFeeAsync(readerProfile.Id);
        var hasUnpaidFine = await db.HasUnpaidFineAsync(readerProfile.Id);
        activeLoans = db.LoanItems.Where(row => row.Loan.ReaderId == request.ReaderId && row.Status == "ON_LOAN");
        var currentLoanCount = await activeLoans.CountAsync();
        eligibility = readerProfile.CanBorrow(policy, hasUnpaidFee, hasUnpaidFine, currentLoanCount + codes.Length,
            hasOverdueLoan: false, clock.Today);
        if (eligibility != System.ComponentModel.DataAnnotations.ValidationResult.Success)
            throw new BusinessException("READER_INELIGIBLE", eligibility.ErrorMessage ?? "Độc giả chưa đủ điều kiện mượn.");
        if (await activeLoans.AnyAsync(row => row.DueDate < clock.Today) && policy.BlockIfOverdue)
            throw new BusinessException("OVERDUE", "Độc giả còn sách quá hạn chưa trả.");

        if (webRequest != null && (webRequest.ReaderId != request.ReaderId || webRequest.Status != "PENDING"
            || webRequest.ExpiresAt <= clock.UtcNow || webRequest.BookCopy.Code != codes[0]))
            throw new BusinessException("BORROW_REQUEST", "Yêu cầu mượn không còn hiệu lực hoặc không khớp bản sao.");
        if (reservation != null && (reservation.ReaderId != request.ReaderId || reservation.Status != "READY"
            || reservation.ReadyUntil <= clock.UtcNow || reservation.BookCopy == null
            || reservation.BookCopy.Code != codes[0]))
            throw new BusinessException("RESERVATION", "Sách đặt trước không còn sẵn sàng để nhận.");
        if (copies.Any(copy => !copy.Book.Active
                || (copy.Status != "AVAILABLE"
                    && !(webRequest != null && copy.Id == webRequest.BookCopyId && copy.Status == "ON_HOLD")
                    && !(reservation != null && copy.Id == reservation.BookCopyId && copy.Status == "ON_HOLD"))))
            throw new BusinessException("COPY_UNAVAILABLE", "Có bản sao không tồn tại, ngừng phục vụ hoặc đang được mượn.");

        var loan = Loan.Create(request.ReaderId, staffId, readerProfile.Id, staffProfile.Id,
            request.RequestKey, fingerprint, policy.Id, clock.UtcNow);
        foreach (var copy in copies)
        {
            copy.MarkOnLoan();
            loan.Items.Add(new LoanItem { BookCopyId = copy.Id, DueDate = clock.Today.AddDays(policy.LoanDays) });
        }
        if (webRequest != null) webRequest.Fulfill(loan);
        if (reservation != null) reservation.Complete();
        db.Loans.Add(loan);
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return loan.Id;
    }
    /// <summary>Creates the official loan after validating the reader, copies, and optional web request.</summary>
    public Task<int> CreateLoanAsync(BorrowRequest request, string staffId, int? requestId = null)
        => BorrowAsync(request, staffId, requestId);

    /// <summary>Creates a loan using reader and staff profile GUIDs from the PRD sequence flow.</summary>
    public async Task<int> CreateLoanAsync(Guid readerProfileId, Guid staffProfileId, int[] copyIds,
        Guid requestKey, int? requestId = null)
    {
        var readerAccountId = await db.GetReaderAccountIdAsync(readerProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        var staffAccountId = await db.GetStaffAccountIdAsync(staffProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ nhân viên.");
        var codes = await db.Copies.Where(x => copyIds.Contains(x.Id)).Select(x => x.Code).ToArrayAsync();
        if (codes.Length != copyIds.Distinct().Count())
            throw new BusinessException("COPY_NOT_FOUND", "Không tìm thấy một hoặc nhiều bản sao đã chọn.");
        return await BorrowAsync(new BorrowRequest(readerAccountId, codes, requestKey), staffAccountId, requestId);
    }

    /// <summary>Checks reader eligibility, selects one available copy, and creates a timed web request.</summary>
    public async Task<int> SubmitBorrowRequestAsync(int bookId, string readerId)
    {
        await ExpireWebRequestsAsync();
        var policy = await CheckWebRequestEligibilityAsync(readerId);
        if (!await db.Books.AnyAsync(x => x.Id == bookId && x.Active))
            throw new BusinessException("NOT_FOUND", "Không tìm thấy đầu sách đang phục vụ.");
        if (await db.BorrowRequests.AnyAsync(x => x.ReaderId == readerId && x.Status == "PENDING" && x.ExpiresAt > clock.UtcNow))
            throw new BusinessException("REQUEST_PENDING", "Hãy hoàn tất hoặc hủy yêu cầu mượn đang chờ trước.");

        var copy = await db.GetAvailableCopyAsync(bookId);
        if (copy == null) throw new BusinessException("NO_AVAILABLE_COPY", "Không còn bản sẵn sàng. Bạn có thể đặt trước đầu sách này.");

        var readerProfileId = (await db.GetReaderProfileAsync(readerId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.")).Id;
        var request = BorrowRequestEntity.Create(readerProfileId, copy.Id, policy.HoldHours);
        request.ReaderId = readerId;
        request.BookCopy = copy;
        request.CreatedAt = clock.UtcNow;
        request.ExpiresAt = clock.UtcNow.AddHours(policy.HoldHours);
        copy.HoldForRequest();
        // Sequence 3.6.19 opens a transaction only after eligibility and copy checks pass.
        await using var tx = await db.BeginTransactionAsync();
        db.BorrowRequests.Add(request);
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return request.Id;
    }

    /// <summary>Returns current and historical web requests after releasing expired holds.</summary>
    public async Task<List<WebBorrowRequestDto>> BorrowRequestsAsync(string? readerId = null)
    {
        await ExpireWebRequestsAsync();
        var query = db.BorrowRequests.AsNoTracking()
            .Include(request => request.BookCopy).ThenInclude(copy => copy.Book).AsQueryable();
        if (!string.IsNullOrWhiteSpace(readerId)) query = query.Where(request => request.ReaderId == readerId);
        var rows = await query.OrderByDescending(request => request.CreatedAt).Take(500)
            .Select(request => new WebBorrowRequestDto(request.Id, request.ReaderId, "",
                request.BookCopy.BookId, request.BookCopy.Book.Title, request.BookCopy.Code,
                request.CreatedAt, request.ExpiresAt, request.Status) { LoanId = request.LoanId })
            .ToListAsync();
        var accountIds = rows.Select(row => row.ReaderId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => accountIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName);
        return rows.Select(row => row with { ReaderName = names.GetValueOrDefault(row.ReaderId, "") }).ToList();
    }

    /// <summary>Cancels a reader-owned request and transfers its released copy to the next reservation.</summary>
    public async Task CancelBorrowRequestAsync(int requestId, string readerId)
    {
        await ExpireWebRequestsAsync();
        var request = await db.BorrowRequests.Include(row => row.BookCopy)
            .SingleOrDefaultAsync(row => row.Id == requestId && row.ReaderId == readerId && row.Status == "PENDING")
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy yêu cầu đang chờ.");
        request.Status = "CANCELLED";
        if (request.BookCopy.Status == "ON_HOLD")
        {
            request.BookCopy.MarkAvailable();
            var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
            await HoldNextReservationAsync(request.BookCopy.BookId, request.BookCopy.Id, policy);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Confirms a web request at the desk and creates the official loan.</summary>
    public async Task<int> ConfirmBorrowRequestAsync(int requestId, string staffId)
    {
        var request = await db.BorrowRequests.Include(row => row.BookCopy)
            .SingleOrDefaultAsync(row => row.Id == requestId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy yêu cầu mượn Web.");
        if (request.Status != "PENDING" || request.ExpiresAt <= clock.UtcNow)
            throw new BusinessException("BORROW_REQUEST", "Yêu cầu mượn không còn hiệu lực.");
        return await BorrowAsync(new BorrowRequest(request.ReaderId, [request.BookCopy.Code], Guid.NewGuid()),
            staffId, requestId);
    }

    /// <summary>Submits a web borrow request using a reader profile GUID.</summary>
    public async Task<BorrowRequestResult> SubmitBorrowRequestAsync(Guid readerProfileId, int bookId)
    {
        try
        {
            var accountId = await db.GetReaderAccountIdAsync(readerProfileId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
            var requestId = await SubmitBorrowRequestAsync(bookId, accountId);
            var request = await db.BorrowRequests.AsNoTracking().SingleAsync(x => x.Id == requestId);
            return new BorrowRequestResult(request.Id, request.Status, request.ExpiresAt);
        }
        catch (BusinessException exception)
        {
            var message = exception.Code is "NO_AVAILABLE_COPY" or "READER_INELIGIBLE"
                ? "Không đủ điều kiện mượn hoặc đã hết bản sao"
                : exception.Message;
            return BorrowRequestResult.Fail(exception.Code, message);
        }
    }

    /// <summary>Releases expired requests and their copies before processing new borrowing work.</summary>
    private async Task ExpireWebRequestsAsync()
    {
        var expired = await db.BorrowRequests.Include(x => x.BookCopy)
            .Where(x => x.Status == "PENDING" && x.ExpiresAt <= clock.UtcNow).ToListAsync();
        var policy = await db.PolicyVersions.OrderByDescending(x => x.Id).FirstAsync();
        foreach (var request in expired)
        {
            request.Status = "EXPIRED";
            if (request.BookCopy.Status == "ON_HOLD")
            {
                request.BookCopy.MarkAvailable();
                await HoldNextReservationAsync(request.BookCopy.BookId, request.BookCopy.Id, policy);
            }
        }
        if (expired.Count > 0) await db.SaveChangesAsync();
    }
    /// <summary>Returns a copy, applies late/damage/loss fines, and serves the next reservation.</summary>
    public async Task ReturnAsync(string code, string staffId, string condition = "GOOD")
    {
        code = code.Trim().ToUpperInvariant();
        var item = await db.GetOpenLoanByBarcodeAsync(code);
        if (item == null) throw new BusinessException("NO_ACTIVE_LOAN", "Bản sao không đang được mượn hoặc đã trả trước đó.");
        condition = condition.ToUpperInvariant();
        if (condition is not ("GOOD" or "DAMAGED" or "LOST")) throw new BusinessException("COPY_CONDITION", "Chọn tình trạng tốt, hư hỏng hoặc thất lạc.");
        item.Status = "RETURNED";
        item.ReturnedAt = clock.UtcNow;
        item.ReturnedBy = staffId;
        item.Loan.Close(clock.UtcNow);
        item.BookCopy.Status = condition switch { "DAMAGED" => "DAMAGED", "LOST" => "LOST", _ => "AVAILABLE" };
        var policy = item.Loan.PolicyVersion;
        var lateDays = Math.Max(0, clock.Today.DayNumber - item.DueDate.DayNumber);
        var lateAmount = lateDays * policy.LateFinePerDay;
        var conditionFine = condition switch
        {
            "DAMAGED" => policy.DamagedFineRate,
            "LOST" => policy.LostFineRate,
            _ => 0m
        };
        if (lateAmount > 0)
            db.Fines.Add(Fine.Create(item.Loan.ReaderId, item.Loan.ReaderProfileId, item.Id, "LATE", lateAmount));
        if (conditionFine > 0)
        {
            var type = condition == "DAMAGED" ? "DAMAGE" : "LOST";
            db.Fines.Add(Fine.Create(item.Loan.ReaderId, item.Loan.ReaderProfileId, item.Id, type, conditionFine));
        }
        if (condition == "GOOD") await HoldNextReservationAsync(item.BookCopy.BookId, item.BookCopy.Id, policy);
        await db.SaveChangesAsync();
    }

    /// <summary>Returns a copy and applies the current fine rules for its condition.</summary>
    public Task ReturnBookAsync(string copyBarcode, string staffId, string condition)
        => ReturnAsync(copyBarcode, staffId, condition);

    /// <summary>Returns a copy using the staff profile GUID shown in the sequence diagram.</summary>
    public async Task ReturnBookAsync(string copyBarcode, Guid staffProfileId, string condition)
    {
        var accountId = await db.GetStaffAccountIdAsync(staffProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ nhân viên.");
        await ReturnBookAsync(copyBarcode, accountId, condition);
    }

    /// <summary>Renews an open loan after checking policy, account, fee, fine, and reservation rules.</summary>
    public async Task<DateOnly> RenewAsync(int loanItemId, string readerId)
    {
        var item = await db.LoanItems.Include(x => x.Loan).ThenInclude(loan => loan.Items)
            .Include(x => x.BookCopy)
            .SingleOrDefaultAsync(x => x.Id == loanItemId && x.Loan.ReaderId == readerId && x.Status == "ON_LOAN")
            ?? throw new BusinessException("LOAN_NOT_FOUND", "Không tìm thấy sách đang mượn để gia hạn.");
        var policy = await db.PolicyVersions.OrderByDescending(x => x.Id).FirstAsync();
        await CheckReaderAccountAsync(await db.Users.FindAsync(readerId), readerId);
        if (item.DueDate < clock.Today) throw new BusinessException("RENEW_OVERDUE", "Sách đã quá hạn, không thể gia hạn.");
        if (item.RenewalCount >= policy.MaxRenewals) throw new BusinessException("RENEW_LIMIT", "Đã sử dụng hết số lần gia hạn cho phép.");
        var hasReservation = await db.Reservations.AnyAsync(x => x.BookId == item.BookCopy.BookId && x.ReaderId != readerId
            && (x.Status == "WAITING" || x.Status == "READY"));
        if (hasReservation)
            throw new BusinessException("RENEW_RESERVED", "Có độc giả khác đang chờ sách này.");
        var hasUnpaidFee = await db.HasUnpaidFeeAsync(item.Loan.ReaderProfileId);
        var loanEligibility = item.Loan.CanRenew(policy, hasReservation, hasUnpaidFee, item.RenewalCount, clock.Today);
        if (loanEligibility != System.ComponentModel.DataAnnotations.ValidationResult.Success
            || !item.Loan.CanRenew(item, policy, hasReservation, clock.Today))
            throw new BusinessException("BR-07", "Không đủ điều kiện gia hạn (BR-07)");
        // Gia hạn đúng chi tiết đang chọn; Loan.UpdateDueDate vẫn xử lý theo aggregate trong diagram.
        item.Loan.UpdateDueDate(item, policy.RenewalDays);
        await db.SaveChangesAsync();
        return item.DueDate;
    }

    /// <summary>Renews an active loan item when policy and reader conditions permit it.</summary>
    public Task<DateOnly> RenewLoanAsync(string readerId, int loanItemId, bool isLibrarian = false)
        => RenewAsync(loanItemId, readerId);

    /// <summary>Renews an active loan item using the reader profile GUID.</summary>
    public async Task<OperationResult> RenewLoanAsync(Guid readerProfileId, int loanItemId, bool isLibrarian)
    {
        try
        {
            var accountId = await db.GetReaderAccountIdAsync(readerProfileId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
            var dueDate = await RenewAsync(loanItemId, accountId);
            return OperationResult.Succeeded($"Gia hạn thành công. Hạn trả mới: {dueDate:dd/MM/yyyy}.");
        }
        catch (BusinessException exception)
        {
            return OperationResult.Failed(exception.Code, exception.Message);
        }
    }

    /// <summary>Returns the new due date for API clients that display the date directly.</summary>
    public async Task<DateOnly> RenewLoanDateAsync(Guid readerProfileId, int loanItemId, bool isLibrarian = false)
    {
        var accountId = await db.GetReaderAccountIdAsync(readerProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        return await RenewAsync(loanItemId, accountId);
    }

    /// <summary>Creates a profile-based loan using the PRD request shape and returns its operation result.</summary>
    public async Task<OperationResult> CreateLoanAsync(Guid readerId, Guid staffId, List<int> copyIds, int? requestId)
    {
        try
        {
            if (copyIds.Count == 0 || copyIds.Distinct().Count() != copyIds.Count)
                throw new BusinessException("INVALID_COPIES", "Chọn ít nhất một bản sao, không lặp lại mã bản sao.");

            var readerAccountId = await db.GetReaderAccountIdAsync(readerId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
            var staffAccountId = await db.GetStaffAccountIdAsync(staffId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ nhân viên.");
            var reader = await db.Readers.SingleAsync(profile => profile.Id == readerId);
            var readerRole = await db.Roles.SingleAsync(role => role.Name == Roles.Reader);
            if (!await db.UserRoles.AnyAsync(role => role.UserId == readerAccountId && role.RoleId == readerRole.Id))
                throw new BusinessException("FORBIDDEN", "Tài khoản được chọn không có vai trò độc giả.");

            var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
            var hasUnpaidFee = await db.HasUnpaidFeeAsync(readerId);
            var hasUnpaidFine = await db.HasUnpaidFineAsync(readerId);
            var activeLoans = db.LoanItems.Where(item => item.Loan.ReaderProfileId == readerId && item.Status == "ON_LOAN");
            var activeLoanCount = await activeLoans.CountAsync();
            var eligibility = reader.CanBorrow(policy, hasUnpaidFee, hasUnpaidFine, activeLoanCount + copyIds.Count,
                hasOverdueLoan: false, clock.Today);
            if (eligibility != System.ComponentModel.DataAnnotations.ValidationResult.Success)
            {
                var errorCode = !reader.Active || reader.CardStatus != "ACTIVE" || reader.CardExpiry < clock.Today
                    ? "CARD_INVALID"
                    : hasUnpaidFee ? "CARD_FEE_UNPAID"
                    : hasUnpaidFine ? "FINE_UNPAID"
                    : "LOAN_LIMIT";
                throw new BusinessException(errorCode, eligibility.ErrorMessage ?? "Độc giả chưa đủ điều kiện mượn.");
            }
            if (await activeLoans.AnyAsync(item => item.DueDate < clock.Today) && policy.BlockIfOverdue)
                throw new BusinessException("OVERDUE", "Độc giả còn sách quá hạn chưa trả.");

            var copies = await db.Copies.Include(copy => copy.Book)
                .Where(copy => copyIds.Contains(copy.Id)).ToListAsync();
            if (copies.Count != copyIds.Count)
                throw new BusinessException("COPY_NOT_FOUND", "Không tìm thấy một hoặc nhiều bản sao đã chọn.");

            BorrowRequestEntity? webRequest = null;
            if (requestId.HasValue)
            {
                webRequest = await db.BorrowRequests.Include(request => request.BookCopy)
                    .SingleOrDefaultAsync(request => request.Id == requestId.Value);
                if (webRequest == null || webRequest.ReaderProfileId != readerId || webRequest.ReaderId != readerAccountId
                    || webRequest.Status != "PENDING" || webRequest.ExpiresAt <= clock.UtcNow
                    || copies.Count != 1 || webRequest.BookCopyId != copies[0].Id)
                    throw new BusinessException("BORROW_REQUEST", "Yêu cầu mượn không còn hiệu lực hoặc không khớp bản sao.");
            }

            if (copies.Any(copy => !copy.Book.Active ||
                    (copy.Status != "AVAILABLE" && !(webRequest != null && copy.Id == webRequest.BookCopyId && copy.Status == "ON_HOLD"))))
                throw new BusinessException("COPY_UNAVAILABLE", "Có bản sao không tồn tại, ngừng phục vụ hoặc đang được mượn.");

            // Sequence 3.6.11 starts its transaction only after the preflight checks pass.
            await using var transaction = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.ReadCommitted);

            // Serialize borrowing for this reader, then refresh the state checked above.
            await db.Readers.Where(profile => profile.Id == readerId)
                .ExecuteUpdateAsync(update => update.SetProperty(profile => profile.Active, profile => profile.Active));
            await db.Entry(reader).ReloadAsync();
            policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
            hasUnpaidFee = await db.HasUnpaidFeeAsync(readerId);
            hasUnpaidFine = await db.HasUnpaidFineAsync(readerId);
            activeLoans = db.LoanItems.Where(item => item.Loan.ReaderProfileId == readerId && item.Status == "ON_LOAN");
            activeLoanCount = await activeLoans.CountAsync();
            eligibility = reader.CanBorrow(policy, hasUnpaidFee, hasUnpaidFine, activeLoanCount + copyIds.Count,
                hasOverdueLoan: false, clock.Today);
            if (eligibility != System.ComponentModel.DataAnnotations.ValidationResult.Success)
                throw new BusinessException("LOAN_LIMIT", eligibility.ErrorMessage ?? "Độc giả chưa đủ điều kiện mượn.");
            if (await activeLoans.AnyAsync(item => item.DueDate < clock.Today) && policy.BlockIfOverdue)
                throw new BusinessException("OVERDUE", "Độc giả còn sách quá hạn chưa trả.");

            // Lock the selected copies in a stable order and re-read their current states.
            foreach (var copy in copies.OrderBy(row => row.Id))
            {
                await db.Copies.Where(row => row.Id == copy.Id)
                    .ExecuteUpdateAsync(update => update.SetProperty(row => row.Status, row => row.Status));
                await db.Entry(copy).ReloadAsync();
                await db.Entry(copy.Book).ReloadAsync();
            }
            if (copies.Any(copy => !copy.Book.Active
                    || (copy.Status != "AVAILABLE" && !(webRequest != null && copy.Id == webRequest.BookCopyId && copy.Status == "ON_HOLD"))))
                throw new BusinessException("COPY_UNAVAILABLE", "Có bản sao không tồn tại, ngừng phục vụ hoặc đang được mượn.");

            if (webRequest != null)
            {
                await db.Entry(webRequest).ReloadAsync();
                await db.Entry(webRequest.BookCopy).ReloadAsync();
                if (webRequest.ReaderProfileId != readerId || webRequest.Status != "PENDING"
                    || webRequest.ExpiresAt <= clock.UtcNow || webRequest.BookCopyId != copies[0].Id)
                    throw new BusinessException("BORROW_REQUEST", "Yêu cầu mượn không còn hiệu lực hoặc không khớp bản sao.");
            }
            var now = clock.UtcNow;
            var requestKey = Guid.NewGuid();
            var fingerprint = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
                readerId + ":" + string.Join(",", copyIds.Order()))));
            var loan = Loan.Create(readerId, staffId, policy.Id, requestId);
            loan.ReaderId = readerAccountId;
            loan.StaffId = staffAccountId;
            loan.RequestKey = requestKey;
            loan.RequestFingerprint = fingerprint;
            loan.CreatedAt = now;
            foreach (var copy in copies)
            {
                copy.MarkOnLoan();
                loan.Items.Add(new LoanItem { BookCopyId = copy.Id, DueDate = clock.Today.AddDays(policy.LoanDays) });
            }
            db.Loans.Add(loan);
            await db.SaveChangesAsync();
            if (webRequest != null)
            {
                webRequest.Fulfill(loan.Id);
                await db.SaveChangesAsync();
            }
            await transaction.CommitAsync();
            return OperationResult.Succeeded("Phiếu mượn đã được tạo.") with { EntityId = loan.Id };
        }
        catch (BusinessException exception)
        {
            return OperationResult.Failed(exception.Code, exception.Message);
        }
    }

    /// <summary>Returns one scanned copy with its final status and calculated fine amount.</summary>
    public async Task<ReturnResult> ReturnBookAsync(string copyBarcode, CopyCondition condition, Guid staffId)
    {
        if (!Enum.IsDefined(condition))
            throw new BusinessException("COPY_CONDITION", "Chọn tình trạng tốt, hư hỏng hoặc thất lạc.");

        var normalizedBarcode = copyBarcode.Trim().ToUpperInvariant();
        var item = await db.GetOpenLoanByBarcodeAsync(normalizedBarcode);
        if (item == null)
            return ReturnResult.NotFound("Không tìm thấy phiếu mượn mở");
        var returnedAt = clock.UtcNow;
        // Pass the exact returned item in a calculation-only loan view; one loan can contain multiple copies.
        var loanForFine = new Loan { PolicyVersion = item.Loan.PolicyVersion, Items = [item] };
        var fineAmount = await FineService.CalculateFineAsync(loanForFine, returnedAt, condition);

        // Keep the sequence's optional branch: create one fine only when the calculated amount is positive.
        if (fineAmount > 0)
        {
            var fineType = condition switch
            {
                CopyCondition.Damaged => "DAMAGE",
                CopyCondition.Lost => "LOST",
                _ => "LATE"
            };
            db.Fines.Add(Fine.Create(item.Loan.ReaderId, item.Loan.ReaderProfileId,
                item.Id, fineType, fineAmount));
        }

        item.Status = "RETURNED";
        item.ReturnedAt = returnedAt;
        item.ReturnedBy = await db.GetStaffAccountIdAsync(staffId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ nhân viên.");
        item.Loan.Close(returnedAt);
        item.BookCopy.UpdateConditionStatus(condition);
        await db.SaveChangesAsync();
        return new ReturnResult(normalizedBarcode, item.BookCopy.Status, fineAmount, returnedAt);
    }

    /// <summary>Returns the paged borrowing history in the ViewModel contract specified by the PRD.</summary>
    public async Task<PagedResult<BorrowHistoryVm>> GetBorrowHistoryAsync(Guid? readerId, HistoryFilterVm filter)
    {
        var page = await GetBorrowHistoryAsync(readerId,
            new BorrowHistoryFilter(filter.Active, filter.Overdue, filter.From, filter.To,
                Math.Max(1, filter.Page), filter.Search));
        return new PagedResult<BorrowHistoryVm>(page.Items.Select(item => new BorrowHistoryVm(item.Id,
            item.LoanId, item.ReaderId, item.ReaderName, item.CopyCode, item.Title, item.BorrowedAt,
            item.DueDate, item.ReturnedAt, item.Status, item.DaysOverdue)
            { ReaderProfileId = item.ReaderProfileId }).ToList(),
            page.Total, page.PageNumber, page.Size);
    }

    /// <summary>Checks reader identity, card validity, current annual fee, and unpaid fines.</summary>
    private async Task CheckReaderAccountAsync(ApplicationUser? reader, string readerId)
    {
        if (reader?.Active != true) throw new BusinessException("READER_BLOCKED", "Tài khoản độc giả đã bị khóa hoặc không tồn tại.");
        if (reader.CardLocked || reader.CardExpiresOn < clock.Today) throw new BusinessException("CARD_INVALID", "Thẻ độc giả đang bị khóa hoặc đã hết hạn.");
        var todayYear = clock.Today.Year;
        if (await db.HasUnpaidFeeAsync(readerId, todayYear)) throw new BusinessException("CARD_FEE_UNPAID", "Phí sử dụng thẻ năm hiện tại chưa được thanh toán.");
        var hasPaidFee = await db.ReaderFees.AnyAsync(x => x.ReaderId == readerId && x.Paid
            && x.StartYear <= todayYear && x.StartYear + x.Years > todayYear);
        if (!hasPaidFee) throw new BusinessException("CARD_FEE_UNPAID", "Phí sử dụng thẻ năm hiện tại chưa được thanh toán.");
        if (await db.HasUnpaidFineAsync(readerId))
            throw new BusinessException("FINE_UNPAID", "Còn tiền phạt chưa thanh toán.");
    }

    /// <summary>Checks account, card, fees, fines, and borrowing limits before a reader makes a web request.</summary>
    public async Task<PolicyVersion> CheckWebRequestEligibilityAsync(string readerId)
    {
        var reader = await db.Users.FindAsync(readerId);
        var readerRole = await db.Roles.SingleAsync(x => x.Name == Roles.Reader);
        if (!await db.UserRoles.AnyAsync(x => x.UserId == readerId && x.RoleId == readerRole.Id))
            throw new BusinessException("FORBIDDEN", "Chức năng này dành cho độc giả.");
        var policy = await db.PolicyVersions.OrderByDescending(x => x.Id).FirstAsync();
        await CheckReaderAccountAsync(reader, readerId);
        var profile = await db.GetReaderProfileAsync(readerId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        var activeLoans = db.LoanItems.Where(x => x.Loan.ReaderId == readerId && x.Status == "ON_LOAN");
        var pendingRequests = await db.BorrowRequests.CountAsync(x => x.ReaderId == readerId && x.Status == "PENDING" && x.ExpiresAt > clock.UtcNow);
        var profileCheck = profile.CanBorrow(policy, await db.HasUnpaidFeeAsync(profile.Id),
            await db.HasUnpaidFineAsync(profile.Id), await activeLoans.CountAsync() + pendingRequests + 1,
            hasOverdueLoan: false, clock.Today);
        if (profileCheck != System.ComponentModel.DataAnnotations.ValidationResult.Success)
            throw new BusinessException("READER_INELIGIBLE", profileCheck.ErrorMessage ?? "Độc giả chưa đủ điều kiện mượn.");
        if (await activeLoans.AnyAsync(x => x.DueDate < clock.Today) && policy.BlockIfOverdue)
            throw new BusinessException("OVERDUE", "Độc giả còn sách quá hạn chưa trả.");
        return policy;
    }

    /// <summary>Moves one available copy to the oldest waiting reservation.</summary>
    private async Task HoldNextReservationAsync(int bookId, int copyId, PolicyVersion policy)
    {
        var reservation = await db.Reservations.Where(x => x.BookId == bookId && x.Status == "WAITING")
            .OrderBy(x => x.CreatedAt).ThenBy(x => x.Id).FirstOrDefaultAsync();
        if (reservation == null) return;
        var copy = await db.Copies.FindAsync(copyId);
        if (copy?.Status != "AVAILABLE") return;
        reservation.SetReady(copy.Id, clock.UtcNow.AddHours(policy.HoldHours));
        copy.HoldForRequest();
    }
    /// <summary>Lọc và phân trang lịch sử mượn theo độc giả, trạng thái, ngày và từ khóa.</summary>
    public async Task<Page<LoanDto>> QueryAsync(string? readerId, bool active, bool overdue, DateOnly? from, DateOnly? to,
        int page = 1, int? loanId = null, string? search = null)
    {
        if (from > to) throw new BusinessException("DATE_RANGE", "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        page = Math.Max(1, page);
        var q = db.LoanItems.AsNoTracking().AsQueryable();
        if (readerId != null) q = q.Where(x => x.Loan.ReaderId == readerId);
        if (loanId.HasValue) q = q.Where(x => x.LoanId == loanId);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            var matchedReaderIds = await db.Users.AsNoTracking().Where(x => x.FullName.Contains(term)
                || (x.UserName != null && x.UserName.Contains(term))).Select(x => x.Id).ToListAsync();
            var matchingLoanId = int.TryParse(term, out var parsedLoanId) ? parsedLoanId : (int?)null;
            q = q.Where(x => x.BookCopy.Code.Contains(term) || x.BookCopy.Book.Title.Contains(term)
                || matchedReaderIds.Contains(x.Loan.ReaderId) || (matchingLoanId.HasValue && x.LoanId == matchingLoanId.Value));
        }
        if (active) q = q.Where(x => x.Status == "ON_LOAN");
        if (overdue) q = q.Where(x => x.Status == "ON_LOAN" && x.DueDate < clock.Today);
        // Loan timestamps are UTC; filters are Vietnamese business dates.
        if (from.HasValue) { var start = from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7); q = q.Where(x => x.Loan.CreatedAt >= start); }
        if (to.HasValue) { var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7); q = q.Where(x => x.Loan.CreatedAt < end); }
        var total = await q.CountAsync();
        var rows = await q.OrderByDescending(x => x.Id).Skip((page - 1) * 20).Take(20)
            .Select(x => new { x.Id, x.LoanId, x.Loan.ReaderId, x.Loan.ReaderProfileId,
                x.BookCopy.Code, x.BookCopy.Book.Title, x.Loan.CreatedAt, x.DueDate, x.ReturnedAt, x.Status }).ToListAsync();
        var ids = rows.Select(x => x.ReaderId).Distinct().ToArray();
        var names = await db.Users.Where(x => ids.Contains(x.Id)).ToDictionaryAsync(x => x.Id, x => x.FullName);
        return new(rows.Select(x => new LoanDto(x.Id, x.LoanId, x.ReaderId, names.GetValueOrDefault(x.ReaderId, ""), x.Code, x.Title,
            x.CreatedAt, x.DueDate, x.ReturnedAt, x.Status, LoanRules.DaysOverdue(x.DueDate, clock.Today, x.Status == "RETURNED"))
            { ReaderProfileId = x.ReaderProfileId }).ToList(), total, page, 20);
    }

    /// <summary>Returns paged circulation history for a reader or an authorized staff query.</summary>
    public Task<Page<LoanDto>> GetBorrowHistoryAsync(string? readerId, bool active, bool overdue, DateOnly? from,
        DateOnly? to, int page = 1, int? loanId = null, string? search = null)
        => QueryAsync(readerId, active, overdue, from, to, page, loanId, search);

    /// <summary>Returns borrowing history using an optional reader profile GUID and a shared filter object.</summary>
    public async Task<Page<LoanDto>> GetBorrowHistoryAsync(Guid? readerProfileId, BorrowHistoryFilter filter)
        => await GetBorrowHistoryAsync(readerProfileId, filter, null);

    /// <summary>Returns profile-based history and optionally limits the result to one loan header.</summary>
    public async Task<Page<LoanDto>> GetBorrowHistoryAsync(Guid? readerProfileId, BorrowHistoryFilter filter, int? loanId)
    {
        string? accountId = null;
        if (readerProfileId.HasValue)
            accountId = await db.GetReaderAccountIdAsync(readerProfileId.Value)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        return await QueryAsync(accountId, filter.Active, filter.Overdue, filter.From, filter.To,
            filter.Page, loanId, filter.Search);
    }
}
