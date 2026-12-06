using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class BookCopy
{
    public int Id { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    [Required, MaxLength(40)] public string Code { get; set; } = "";
    [MaxLength(80)] public string Location { get; set; } = "";
    public string Status { get; set; } = "AVAILABLE";

    /// <summary>Generates a short barcode for a newly registered physical copy.</summary>
    public static string GenerateUniqueBarcode() => "CP" + Guid.NewGuid().ToString("N")[..10].ToUpperInvariant();

    /// <summary>Builds a readable barcode candidate for the selected book and copy sequence.</summary>
    public static string GenerateUniqueBarcode(int bookId, int sequence)
        => $"CP{bookId:D4}{sequence:D4}";

    /// <summary>Creates an available physical copy using the book, barcode, and shelf from the diagram.</summary>
    public static BookCopy Create(int bookId, string barcode, string shelf) => new()
    {
        BookId = bookId,
        Code = barcode.Trim().ToUpperInvariant(),
        Location = shelf.Trim(),
        Status = "AVAILABLE"
    };

    /// <summary>Marks a copy as temporarily held for a web request or reservation.</summary>
    public void HoldForRequest() => Status = "ON_HOLD";

    /// <summary>Marks a copy as checked out on an official loan.</summary>
    public void MarkOnLoan() => Status = "ON_LOAN";

    /// <summary>Returns a good copy to the available shelf.</summary>
    public void MarkAvailable() => Status = "AVAILABLE";

    /// <summary>Updates a returned copy to the status selected in the return workflow.</summary>
    public void UpdateConditionStatus(CopyCondition condition)
        => Status = condition switch
        {
            CopyCondition.Good => "AVAILABLE",
            CopyCondition.Damaged => "DAMAGED",
            CopyCondition.Lost => "LOST",
            _ => throw new BusinessException("COPY_CONDITION", "Chọn tình trạng tốt, hư hỏng hoặc thất lạc.")
        };
}
