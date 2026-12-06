using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class Loan
{
    public int Id { get; set; }
    public string ReaderId { get; set; } = "";
    public string StaffId { get; set; } = "";
    public Guid ReaderProfileId { get; set; }
    public Guid StaffProfileId { get; set; }
    public Guid RequestKey { get; set; }
    public string RequestFingerprint { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    [MaxLength(20)] public string Status { get; set; } = "OPEN";
    public DateTime? ClosedAt { get; set; }
    public int PolicyVersionId { get; set; }
    public PolicyVersion PolicyVersion { get; set; } = null!;
    public List<LoanItem> Items { get; set; } = [];

    /// <summary>Creates a loan using the reader and staff profile identifiers from the class diagram.</summary>
    public static Loan Create(Guid readerId, Guid staffId, int policyVersionId, int? requestId)
    {
        // The request is linked through BorrowRequest.Fulfill after the loan receives its database ID.
        _ = requestId;
        return new Loan
        {
            ReaderId = readerId.ToString(),
            StaffId = staffId.ToString(),
            ReaderProfileId = readerId,
            StaffProfileId = staffId,
            PolicyVersionId = policyVersionId,
            RequestKey = Guid.NewGuid(),
            CreatedAt = DateTime.UtcNow
        };
    }

    /// <summary>Creates a new loan aggregate with its reader, staff member, and policy snapshot.</summary>
    public static Loan Create(string readerId, string staffId, Guid readerProfileId, Guid staffProfileId,
        Guid requestKey, string fingerprint, int policyVersionId, DateTime createdAt)
        => new() { ReaderId = readerId, StaffId = staffId, RequestKey = requestKey, RequestFingerprint = fingerprint,
            ReaderProfileId = readerProfileId, StaffProfileId = staffProfileId,
            PolicyVersionId = policyVersionId, CreatedAt = createdAt };

    /// <summary>Checks the common renewal rules for one active item in this loan.</summary>
    public bool CanRenew(LoanItem item, PolicyVersion policy, bool hasReservation, DateOnly today)
        => item.Status == "ON_LOAN" && item.DueDate >= today && item.RenewalCount < policy.MaxRenewals && !hasReservation;

    /// <summary>Checks whether this loan has an item eligible for renewal using the PRD signature.</summary>
    public ValidationResult CanRenew(PolicyVersion policy, bool hasReservation)
    {
        var today = new BusinessClock().Today;
        var hasEligibleItem = Items.Any(item => item.Status == "ON_LOAN"
            && item.DueDate >= today && item.RenewalCount < policy.MaxRenewals);
        if (!hasEligibleItem || hasReservation)
            return new ValidationResult("Phiếu mượn không đủ điều kiện gia hạn.");
        return ValidationResult.Success!;
    }

    /// <summary>Validates the policy, reservation, unpaid-fee, and renewal-count rules in the PRD.</summary>
    public ValidationResult CanRenew(PolicyVersion policy, bool hasPendingReservation,
        bool hasUnpaidFee, int currentRenewalCount)
    {
        if (hasPendingReservation) return new ValidationResult("Có độc giả khác đang chờ sách này.");
        if (hasUnpaidFee) return new ValidationResult("Phí sử dụng thẻ năm hiện tại chưa được thanh toán.");
        if (currentRenewalCount >= policy.MaxRenewals)
            return new ValidationResult("Đã sử dụng hết số lần gia hạn cho phép.");
        if (!Items.Any(item => item.Status == "ON_LOAN" && item.DueDate >= new BusinessClock().Today))
            return new ValidationResult("Sách đã quá hạn hoặc không còn đang được mượn.");
        return ValidationResult.Success!;
    }

    /// <summary>Extends one loan item's due date and records the renewal.</summary>
    public void UpdateDueDate(LoanItem item, int renewalDays)
    {
        item.DueDate = item.DueDate.AddDays(renewalDays);
        item.RenewalCount++;
    }

    /// <summary>Extends the due date of each active item in this loan aggregate.</summary>
    public void UpdateDueDate(int renewalDays)
    {
        foreach (var item in Items.Where(item => item.Status == "ON_LOAN"))
        {
            item.DueDate = item.DueDate.AddDays(renewalDays);
            item.RenewalCount++;
        }
    }

    /// <summary>Closes the loan header after every item has been returned.</summary>
    public void Close(DateTime closedAt)
    {
        if (Items.Count > 0 && Items.All(x => x.Status != "ON_LOAN"))
        {
            Status = "CLOSED";
            ClosedAt = closedAt;
        }
    }
}
