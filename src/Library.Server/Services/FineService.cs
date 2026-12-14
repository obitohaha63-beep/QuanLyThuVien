using Library.Core;
using Library.Server.Data;
using Microsoft.EntityFrameworkCore;

namespace Library.Server.Services;

/// <summary>Calculates policy fines and records their payment through the EF Core context.</summary>
public sealed class FineService(LibraryDbContext db, IBusinessClock clock) : IFineService
{
    /// <summary>Calculates late and condition fines from the policy snapshot attached to a loan.</summary>
    public static decimal CalculateFine(LoanItem item, PolicyVersion policy, DateOnly today, string condition)
    {
        var lateDays = Math.Max(0, today.DayNumber - item.DueDate.DayNumber);
        var late = lateDays * policy.LateFinePerDay;
        var conditionFine = condition.ToUpperInvariant() switch
        {
            "DAMAGED" => policy.DamagedFineRate,
            "LOST" => policy.LostFineRate,
            _ => 0m
        };
        return late + conditionFine;
    }

    /// <summary>Calculates a fine using the policy version already loaded with the loan.</summary>
    public static Task<decimal> CalculateFineAsync(Loan loan, LoanItem item, DateOnly today, string condition)
        => Task.FromResult(CalculateFine(item, loan.PolicyVersion, today, condition));

    /// <summary>Calculates a return fine from the PRD return timestamp and condition.</summary>
    public static Task<decimal> CalculateFineAsync(Loan loan, DateTime returnedAt, CopyCondition condition)
    {
        var item = loan.Items.FirstOrDefault(row => row.Status == "ON_LOAN")
            ?? throw new BusinessException("LOAN_ITEM", "Không còn bản sách đang mượn trong phiếu.");
        var utcReturnedAt = returnedAt.Kind == DateTimeKind.Utc
            ? returnedAt : DateTime.SpecifyKind(returnedAt, DateTimeKind.Utc);
        var vietnamTimeZone = TimeZoneInfo.FindSystemTimeZoneById(OperatingSystem.IsWindows()
            ? "SE Asia Standard Time"
            : "Asia/Ho_Chi_Minh");
        var businessDate = DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(utcReturnedAt, vietnamTimeZone));
        return CalculateFineAsync(loan, item, businessDate, condition.ToString().ToUpperInvariant());
    }

    /// <summary>Calculates a return fine using the sequence diagram signature (loan, now, condition string).</summary>
    public Task<decimal> CalculateFineAsync(Loan loan, DateTime returnedAt, string condition)
        => CalculateFineAsync(loan, returnedAt, Enum.Parse<CopyCondition>(condition, true));

    /// <summary>Lists fine records for one account or for the staff management screen.</summary>
    public Task<List<FineDto>> GetFinesAsync(string? readerId)
        => ListFinesAsync(query => string.IsNullOrWhiteSpace(readerId)
            ? query : query.Where(fine => fine.ReaderId == readerId));

    /// <summary>Lists fine history for one reader profile GUID.</summary>
    public Task<List<FineDto>> GetFinesAsync(Guid readerProfileId)
        => ListFinesAsync(query => query.Where(fine => fine.ReaderProfileId == readerProfileId));

    /// <summary>Creates one policy-calculated fine linked to the reader and loan item.</summary>
    public async Task<int> CreateFineAsync(string readerId, int? loanItemId, string fineType)
    {
        fineType = fineType.Trim().ToUpperInvariant();
        var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
        decimal amount;
        if (fineType == "LATE")
        {
            if (!loanItemId.HasValue)
                throw new BusinessException("LOAN_ITEM_REQUIRED", "Tiền phạt trễ hạn cần gắn với chi tiết phiếu mượn.");
            var item = await db.LoanItems.Include(row => row.Loan)
                .SingleOrDefaultAsync(row => row.Id == loanItemId.Value && row.Loan.ReaderId == readerId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy giao dịch mượn liên quan.");
            amount = Math.Max(0, clock.Today.DayNumber - item.DueDate.DayNumber) * policy.LateFinePerDay;
        }
        else if (fineType == "DAMAGE") amount = policy.DamagedFineRate;
        else if (fineType == "LOST") amount = policy.LostFineRate;
        else throw new BusinessException("FINE_TYPE", "Loại phạt không hợp lệ.");

        if (amount <= 0) throw new BusinessException("FINE_ZERO", "Mức phạt hiện tại bằng 0, không cần lập khoản thu.");
        if (loanItemId.HasValue && await db.Fines.AnyAsync(fine => fine.LoanItemId == loanItemId && fine.Type == fineType))
            throw new BusinessException("FINE_EXISTS", "Đã có khoản phạt cùng loại cho giao dịch này.");
        var reader = await db.Readers.SingleOrDefaultAsync(profile => profile.AccountId == readerId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        var fine = Fine.Create(readerId, reader.Id, loanItemId, fineType, amount);
        db.Fines.Add(fine);
        await db.SaveChangesAsync();
        return fine.Id;
    }

    /// <summary>Creates a fine from the request model used by the staff screen.</summary>
    public async Task<Fine> CreateFineAsync(FineVm model)
    {
        InputValidation.EnsureValid(model);
        var reader = await db.Readers.SingleOrDefaultAsync(profile => profile.Id == model.ReaderId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        var fineType = model.FineType.Trim().ToUpperInvariant();
        if (fineType is not ("LATE" or "DAMAGE" or "LOST"))
            throw new BusinessException("FINE_TYPE", "Loại phạt không hợp lệ.");
        if (model.Amount <= 0) throw new BusinessException("FINE_AMOUNT", "Số tiền phạt phải lớn hơn 0.");
        if (model.LoanItemId.HasValue && !await db.LoanItems.AnyAsync(item =>
                item.Id == model.LoanItemId.Value && item.Loan.ReaderProfileId == model.ReaderId))
            throw new BusinessException("NOT_FOUND", "Không tìm thấy giao dịch mượn liên quan.");
        if (model.LoanItemId.HasValue && await db.Fines.AnyAsync(item =>
                item.LoanItemId == model.LoanItemId && item.Type == fineType))
            throw new BusinessException("FINE_EXISTS", "Đã có khoản phạt cùng loại cho giao dịch này.");

        var fine = Fine.Create(reader.AccountId, reader.Id, model.LoanItemId, fineType, model.Amount);
        db.Fines.Add(fine);
        await db.SaveChangesAsync();
        return fine;
    }

    /// <summary>Records payment and returns a stable operation result to the API controller.</summary>
    public async Task<OperationResult> CollectFineAsync(int fineId, decimal amountPaid, DateTime paidAt)
    {
        var fine = await db.Fines.SingleOrDefaultAsync(row => row.Id == fineId);
        if (fine == null) return OperationResult.Fail("NOT_FOUND", "Không tìm thấy phiếu phạt.");
        if (fine.Paid) return OperationResult.Fail("ALREADY_PAID", "Khoản phạt này đã được thanh toán.");
        if (!fine.MarkPaid(amountPaid, paidAt))
            return OperationResult.Fail("PAYMENT_SHORT", "Số tiền nhận chưa đủ để thanh toán khoản phạt.");
        await db.SaveChangesAsync();
        return OperationResult.Succeeded("Đã thu tiền phạt.");
    }

    /// <summary>Records fine payment for legacy callers that display failures as exceptions.</summary>
    public async Task CollectFineAsync(int fineId, decimal amountPaid, DateTime? paidAt = null)
    {
        var result = await CollectFineAsync(fineId, amountPaid, paidAt ?? clock.UtcNow);
        if (!result.Success)
            throw new BusinessException(result.ErrorCode ?? "FINE_PAYMENT", result.Message);
    }

    /// <summary>Maps persisted fine rows to the response DTO without loading unrelated accounts.</summary>
    private async Task<List<FineDto>> ListFinesAsync(
        Func<IQueryable<Fine>, IQueryable<Fine>> filter)
    {
        var rows = await filter(db.Fines.AsNoTracking()).OrderByDescending(fine => fine.CreatedAt)
            .Take(500).ToListAsync();
        var readerIds = rows.Select(fine => fine.ReaderId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => readerIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName);
        return rows.Select(fine => new FineDto(fine.Id, fine.ReaderId,
            names.GetValueOrDefault(fine.ReaderId, ""), fine.LoanItemId, fine.Type, fine.Amount,
            fine.Paid, fine.CreatedAt, fine.PaidAt)).ToList();
    }
}
