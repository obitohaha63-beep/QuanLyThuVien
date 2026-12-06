using System.ComponentModel.DataAnnotations;

namespace Library.Core;

/// <summary>Stores an unpaid or paid penalty separately from the annual card fee.</summary>
public class Fine
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string ReaderId { get; set; } = "";
    public Guid ReaderProfileId { get; set; }
    public int? LoanItemId { get; set; }
    public string Type { get; set; } = "LATE";
    public decimal Amount { get; set; }
    public bool Paid { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? PaidAt { get; set; }

    /// <summary>Creates a new unpaid fine linked to the reader and loan item.</summary>
    public static Fine Create(string readerId, Guid readerProfileId, int? loanItemId, string fineType, decimal amount)
        => new() { ReaderId = readerId, ReaderProfileId = readerProfileId, LoanItemId = loanItemId,
            Type = fineType, Amount = amount };

    /// <summary>Marks a fully collected fine as paid.</summary>
    public void MarkPaid(DateTime paidAt)
    {
        Paid = true;
        PaidAt = paidAt;
    }

    /// <summary>Marks the fine paid only when the full fine amount is received.</summary>
    public bool MarkPaid(decimal amountPaid, DateTime paidAt)
    {
        if (amountPaid < Amount) return false;
        MarkPaid(paidAt);
        return true;
    }
}
