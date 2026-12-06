using Library.Core;
using Library.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library.Server.Services;

/// <summary>Creates annual reader fees, records payment, and extends the linked card.</summary>
public sealed class FeeService(LibraryDbContext db, UserManager<ApplicationUser> users,
    IBusinessClock clock) : IFeeService
{
    /// <summary>Calculates the annual card amount from the configured rate and number of years.</summary>
    public static decimal CalculateAnnualFee(decimal annualRate, int years)
        => ReaderFee.CalculateAmount(annualRate, years);

    /// <summary>Lists fee history for an Identity account used by the Web reader screen.</summary>
    public Task<List<ReaderFeeVm>> GetReaderFeesAsync(string? readerId)
        => ListFeesAsync(readerId, null);

    /// <summary>Lists fee history for a reader profile GUID used by the Desktop screen.</summary>
    public Task<List<ReaderFeeVm>> GetReaderFeesAsync(Guid readerProfileId)
        => ListFeesAsync(null, readerProfileId);

    /// <summary>Creates one unpaid fee using an Identity account ID for compatible API callers.</summary>
    public async Task<int> CreateAnnualFeeAsync(string readerId, int years)
        => (await CreateAnnualFeeRecordAsync(readerId, years)).Id;

    /// <summary>Creates one unpaid fee for a reader profile and returns the tracked entity.</summary>
    public async Task<ReaderFee> CreateAnnualFeeAsync(Guid readerProfileId, int years)
    {
        var reader = await db.Readers.SingleOrDefaultAsync(profile => profile.Id == readerProfileId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy hồ sơ độc giả.");
        return await CreateAnnualFeeRecordAsync(reader.AccountId, years);
    }

    /// <summary>Records a payment and applies the matching fee period to the reader card.</summary>
    public async Task RecordPaymentAsync(int feeId, decimal amountPaid, DateTime? paidAt = null)
    {
        var result = await RecordPaymentAsync(feeId, amountPaid, paidAt ?? clock.UtcNow);
        if (!result.Success)
            throw new BusinessException(result.ErrorCode ?? "FEE_PAYMENT", result.Message);
    }

    /// <summary>Records payment using the timestamp and operation-result contract in the PRD.</summary>
    public async Task<OperationResult> RecordPaymentAsync(int feeId, decimal amountPaid, DateTime paidAt)
    {
        try
        {
            var fee = await db.ReaderFees.SingleOrDefaultAsync(row => row.Id == feeId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy khoản phí.");
            if (fee.Paid)
                throw new BusinessException("ALREADY_PAID", "Khoản phí này đã được thanh toán.");
            if (!fee.MarkPaid(amountPaid, paidAt))
                throw new BusinessException("PAYMENT_SHORT", "Số tiền nhận chưa đủ để thanh toán khoản phí.");

            var account = await users.FindByIdAsync(fee.ReaderId)
                ?? throw new BusinessException("READER_NOT_FOUND", "Không tìm thấy tài khoản độc giả.");
            var profile = await db.Readers.SingleOrDefaultAsync(reader => reader.Id == fee.ReaderProfileId)
                ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");

            if (string.IsNullOrWhiteSpace(account.CardNumber))
                account.CardNumber = "TV" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant();
            var cardStart = account.CardExpiresOn is { } expiry && expiry >= clock.Today
                ? expiry : clock.Today;
            var cardExpiry = cardStart.AddYears(fee.Years);

            // FeeService applies the payment to Reader's domain behavior before saving.
            profile.CardCode = account.CardNumber;
            profile.Email = account.Email ?? profile.Email;
            profile.Phone = account.PhoneNumber ?? "";
            profile.Active = account.Active;
            profile.ExtendCardExpiry(cardExpiry.ToDateTime(TimeOnly.MinValue));
            if (account.CardLocked) profile.CardStatus = "LOCKED";

            account.CardExpiresOn = cardExpiry;
            account.CardLocked = profile.CardStatus == "LOCKED";
            var identityUpdate = await users.UpdateAsync(account);
            if (!identityUpdate.Succeeded)
                throw new BusinessException("IDENTITY_UPDATE",
                    string.Join(" ", identityUpdate.Errors.Select(error => error.Description)));

            await db.SaveChangesAsync();
            return OperationResult.Succeeded("Đã thu phí thẻ.");
        }
        catch (BusinessException exception)
        {
            return OperationResult.Fail(exception.Code, exception.Message);
        }
    }

    /// <summary>Creates an annual fee after validating the reader and policy period.</summary>
    private async Task<ReaderFee> CreateAnnualFeeRecordAsync(string readerAccountId, int years)
    {
        if (years is < 1 or > 10)
            throw new BusinessException("CARD_TERM", "Số năm đăng ký phải từ 1 đến 10.");
        var account = await users.FindByIdAsync(readerAccountId)
            ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy tài khoản độc giả.");
        if (account.CardLocked)
            throw new BusinessException("CARD_LOCKED", "Mở khóa thẻ trước khi tạo phí sử dụng.");

        var policy = await db.PolicyVersions.OrderByDescending(version => version.Id).FirstAsync();
        if (policy.AnnualReaderFee <= 0)
            throw new BusinessException("FEE_NOT_CONFIGURED", "Quản trị viên chưa cấu hình phí thẻ năm.");
        if (years > policy.CardYears)
            throw new BusinessException("CARD_TERM", $"Mỗi lần cấp/gia hạn tối đa {policy.CardYears} năm theo quy định hiện hành.");

        var profile = await db.Readers.SingleOrDefaultAsync(reader => reader.AccountId == readerAccountId)
            ?? throw new BusinessException("READER_PROFILE", "Tài khoản chưa có hồ sơ độc giả.");
        var startYear = account.CardExpiresOn is { } expiry && expiry.Year >= clock.Today.Year
            ? expiry.Year : clock.Today.Year;
        var endYear = startYear + years;
        var periodExists = await db.ReaderFees.AnyAsync(fee => fee.ReaderProfileId == profile.Id
            && fee.StartYear < endYear && startYear < fee.StartYear + fee.Years);
        if (periodExists)
            throw new BusinessException("FEE_EXISTS", "Đã có khoản phí cho một phần hoặc toàn bộ kỳ này.");

        var feeRecord = ReaderFee.Create(profile.Id, policy, years);
        feeRecord.ReaderId = account.Id;
        feeRecord.StartYear = startYear;
        feeRecord.Amount = CalculateAnnualFee(policy.AnnualReaderFee, years);
        db.ReaderFees.Add(feeRecord);
        await db.SaveChangesAsync();
        return feeRecord;
    }

    /// <summary>Queries fee rows and joins display names without loading unrelated accounts.</summary>
    private async Task<List<ReaderFeeVm>> ListFeesAsync(string? accountId, Guid? readerProfileId)
    {
        var query = db.ReaderFees.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(accountId)) query = query.Where(fee => fee.ReaderId == accountId);
        if (readerProfileId.HasValue) query = query.Where(fee => fee.ReaderProfileId == readerProfileId.Value);
        var rows = await query.OrderByDescending(fee => fee.StartYear).ThenByDescending(fee => fee.Id)
            .Take(500).ToListAsync();
        var accountIds = rows.Select(fee => fee.ReaderId).Distinct().ToArray();
        var names = await db.Users.AsNoTracking().Where(user => accountIds.Contains(user.Id))
            .ToDictionaryAsync(user => user.Id, user => user.FullName);
        return rows.Select(fee => new ReaderFeeVm(fee.Id, fee.ReaderId,
            names.GetValueOrDefault(fee.ReaderId, ""), fee.StartYear, fee.Years,
            fee.CalculateAmount(), fee.Paid, fee.CreatedAt, fee.PaidAt)).ToList();
    }
}
