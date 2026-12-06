namespace Library.Core;

public class LoanItem
{
    public int Id { get; set; }
    public int LoanId { get; set; }
    public Loan Loan { get; set; } = null!;
    public int BookCopyId { get; set; }
    public BookCopy BookCopy { get; set; } = null!;
    public DateOnly DueDate { get; set; }
    public DateTime? ReturnedAt { get; set; }
    public string? ReturnedBy { get; set; }
    public string Status { get; set; } = "ON_LOAN";
    public int RenewalCount { get; set; }
}
