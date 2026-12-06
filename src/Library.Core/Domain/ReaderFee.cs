using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Core;

/// <summary>Tracks one annual membership charge and its payment state.</summary>
public class ReaderFee
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string ReaderId { get; set; } = "";
    public Guid ReaderProfileId { get; set; }
    public int PolicyVersionId { get; set; }
    public int StartYear { get; set; }
    public int Years { get; set; } = 1;
    public decimal Amount { get; set; }
    public bool Paid { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }
    [NotMapped] public DateOnly FeePeriodEnd => new(StartYear + Years, 12, 31);

    /// <summary>Calculates an annual fee from the current policy rate and requested term.</summary>
    public static decimal CalculateAmount(decimal annualRate, int years) => annualRate * years;

    /// <summary>Returns the fee amount already calculated for this persisted fee.</summary>
    public decimal CalculateAmount() => Amount;

    /// <summary>Creates an annual fee from the selected reader profile and policy snapshot.</summary>
    public static ReaderFee Create(Guid readerId, PolicyVersion policy, int years) => new()
    {
        ReaderId = readerId.ToString(),
        ReaderProfileId = readerId,
        PolicyVersionId = policy.Id,
        StartYear = DateTime.Today.Year,
        Years = years,
        Amount = CalculateAmount(policy.AnnualReaderFee, years),
        Paid = false
    };

    /// <summary>Creates one unpaid reader fee after its total amount has been calculated.</summary>
    public static ReaderFee Create(string readerId, Guid readerProfileId, int startYear, int years, decimal amount)
        => new() { ReaderId = readerId, ReaderProfileId = readerProfileId, StartYear = startYear, Years = years,
            Amount = amount };

    /// <summary>Marks the fee as paid after staff receives the full amount.</summary>
    public void MarkPaid(DateTime paidAt)
    {
        Paid = true;
        PaidAt = paidAt;
    }

    /// <summary>Marks the annual fee paid only when the full required amount is received.</summary>
    public bool MarkPaid(decimal amountPaid, DateTime paidAt)
    {
        if (amountPaid < Amount) return false;
        MarkPaid(paidAt);
        return true;
    }
}
