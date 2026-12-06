namespace Library.Core.Domain;

/// <summary>A reader's timed request to borrow one available physical copy.</summary>
public class BorrowRequest
{
    /// <summary>Database key for this request.</summary>
    public int Id { get; set; }
    /// <summary>Identity account key retained for account and loan compatibility.</summary>
    public string ReaderId { get; set; } = "";
    /// <summary>Stable reader-profile identifier used by the domain flows.</summary>
    public Guid ReaderProfileId { get; set; }
    /// <summary>Physical copy held while the reader completes the pickup flow.</summary>
    public int BookCopyId { get; set; }
    /// <summary>Physical copy held while the reader completes the pickup flow.</summary>
    public BookCopy BookCopy { get; set; } = null!;
    /// <summary>Loan created when staff confirms pickup.</summary>
    public int? LoanId { get; set; }
    /// <summary>Loan created when staff confirms pickup.</summary>
    public Loan? Loan { get; set; }
    /// <summary>Creation time for this timed request.</summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    /// <summary>Expiry time after which the held copy is released.</summary>
    public DateTime ExpiresAt { get; set; }
    /// <summary>Current workflow state such as PENDING, FULFILLED, CANCELLED, or EXPIRED.</summary>
    public string Status { get; set; } = "PENDING";

    /// <summary>Creates a timed request for one reader profile and physical copy.</summary>
    public static BorrowRequest Create(Guid readerId, int copyId, int holdHours) => new()
    {
        ReaderId = readerId.ToString(),
        ReaderProfileId = readerId,
        BookCopyId = copyId,
        CreatedAt = DateTime.UtcNow,
        ExpiresAt = DateTime.UtcNow.AddHours(holdHours),
        Status = "PENDING"
    };

    /// <summary>Creates a pending request and marks its available copy as held.</summary>
    public static BorrowRequest Create(string readerAccountId, Guid readerProfileId, BookCopy copy,
        DateTime createdAt, DateTime expiresAt)
    {
        copy.HoldForRequest();
        return new BorrowRequest
        {
            ReaderId = readerAccountId, ReaderProfileId = readerProfileId,
            BookCopy = copy, BookCopyId = copy.Id, CreatedAt = createdAt,
            ExpiresAt = expiresAt, Status = "PENDING"
        };
    }

    /// <summary>Links a fulfilled web request to the loan created at the circulation desk.</summary>
    public void Fulfill(Loan loan)
    {
        Loan = loan;
        Status = "FULFILLED";
    }

    /// <summary>Marks the request fulfilled after a loan has been saved.</summary>
    public void Fulfill(int loanId)
    {
        LoanId = loanId;
        Status = "FULFILLED";
    }

    /// <summary>Marks the request as fulfilled (parameterless overload for sequence diagram compatibility).</summary>
    public void Fulfill()
    {
        Status = "FULFILLED";
    }
}
