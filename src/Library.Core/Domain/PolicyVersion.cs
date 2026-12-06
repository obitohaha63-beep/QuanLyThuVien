using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class PolicyVersion
{
    public int Id { get; set; }
    public int MaxLoans { get; set; } = 3;
    public int LoanDays { get; set; } = 14;
    public bool BlockIfOverdue { get; set; } = true;
    public int MaxRenewals { get; set; } = 1;
    public int RenewalDays { get; set; } = 7;
    public int HoldHours { get; set; } = 72;
    public int CardYears { get; set; } = 1;
    public decimal AnnualReaderFee { get; set; } = 50000;
    public decimal LateFinePerDay { get; set; } = 1000;
    public decimal DamagedFineRate { get; set; } = 50000;
    public decimal LostFineRate { get; set; } = 200000;
    public int ReservationLimit { get; set; } = 3;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string CreatedBy { get; set; } = "seed";

    /// <summary>Creates a policy version from the DTO defined in the class diagram.</summary>
    public static PolicyVersion Create(PolicyUpdateDto model) => new()
    {
        MaxLoans = model.MaxLoans,
        LoanDays = model.LoanDays,
        BlockIfOverdue = model.BlockIfOverdue,
        MaxRenewals = model.MaxRenewals,
        RenewalDays = model.RenewalDays,
        HoldHours = model.HoldHours,
        CardYears = model.CardYears,
        AnnualReaderFee = model.AnnualReaderFee,
        LateFinePerDay = model.LateFinePerDay,
        DamagedFineRate = model.DamagedFineRate,
        LostFineRate = model.LostFineRate,
        ReservationLimit = model.ReservationLimit
    };

    /// <summary>Creates a policy version from the ViewModel submitted by the Manager form.</summary>
    public static PolicyVersion Create(PolicyVm model) => new()
    {
        MaxLoans = model.MaxLoans,
        LoanDays = model.LoanDays,
        BlockIfOverdue = model.BlockIfOverdue,
        MaxRenewals = model.MaxRenewals,
        RenewalDays = model.RenewalDays,
        HoldHours = model.HoldHours,
        CardYears = model.CardYears,
        AnnualReaderFee = model.AnnualReaderFee,
        LateFinePerDay = model.LateFinePerDay,
        DamagedFineRate = model.DamagedFineRate,
        LostFineRate = model.LostFineRate,
        ReservationLimit = model.ReservationLimit
    };

    /// <summary>Checks all policy values before a manager saves a new version.</summary>
    public ValidationResult Validate()
    {
        if (MaxLoans is < 1 or > 50) return new ValidationResult("Số sách mượn tối đa phải từ 1 đến 50.");
        if (LoanDays is < 1 or > 365) return new ValidationResult("Thời hạn mượn phải từ 1 đến 365 ngày.");
        if (MaxRenewals is < 0 or > 20 || RenewalDays is < 1 or > 365)
            return new ValidationResult("Thông tin gia hạn không hợp lệ.");
        if (HoldHours is < 1 or > 1440 || CardYears is < 1 or > 10)
            return new ValidationResult("Thời hạn giữ sách hoặc thẻ không hợp lệ.");
        if (AnnualReaderFee < 0 || LateFinePerDay < 0 || DamagedFineRate < 0 || LostFineRate < 0)
            return new ValidationResult("Phí và tiền phạt không được âm.");
        if (ReservationLimit is < 0 or > 50)
            return new ValidationResult("Giới hạn đặt trước phải từ 0 đến 50.");
        return ValidationResult.Success!;
    }
}
