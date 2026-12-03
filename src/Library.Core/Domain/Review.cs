using System.ComponentModel.DataAnnotations;

namespace Library.Core;

/// <summary>A reader's rating and comment for a book they have borrowed.</summary>
public class Review
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string ReaderId { get; set; } = "";
    public Guid ReaderProfileId { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    [Range(1, 5)] public int Stars { get; set; }
    [MaxLength(1000)] public string Comment { get; set; } = "";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }

    /// <summary>Creates a reader review after the borrowing eligibility check succeeds.</summary>
    public static Review Create(string readerId, Guid readerProfileId, int bookId, int stars, string comment)
        => new() { ReaderId = readerId, ReaderProfileId = readerProfileId, BookId = bookId,
            Stars = stars, Comment = comment.Trim() };

    /// <summary>Updates an existing review while preserving its original creation timestamp.</summary>
    public void Update(int stars, string comment, DateTime updatedAt)
    {
        Stars = stars;
        Comment = comment.Trim();
        UpdatedAt = updatedAt;
    }
}
