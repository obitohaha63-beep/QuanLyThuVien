using System.ComponentModel.DataAnnotations;

namespace Library.Core;

/// <summary>A queue entry for a book that currently has no available copies.</summary>
public class Reservation
{
    public int Id { get; set; }
    [Required, MaxLength(450)] public string ReaderId { get; set; } = "";
    public Guid ReaderProfileId { get; set; }
    public int BookId { get; set; }
    public Book Book { get; set; } = null!;
    public int? BookCopyId { get; set; }
    public BookCopy? BookCopy { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ReadyUntil { get; set; }
    public string Status { get; set; } = "WAITING";

    /// <summary>Creates a waiting reservation for one reader profile and book.</summary>
    public static Reservation Create(Guid readerId, int bookId) => new()
    {
        ReaderId = readerId.ToString(),
        ReaderProfileId = readerId,
        BookId = bookId,
        CreatedAt = DateTime.UtcNow,
        Status = "WAITING"
    };

    /// <summary>Creates a waiting reservation linked to the reader profile and book.</summary>
    public static Reservation Create(string readerAccountId, Guid readerProfileId, int bookId, DateTime createdAt)
        => new() { ReaderId = readerAccountId, ReaderProfileId = readerProfileId,
            BookId = bookId, CreatedAt = createdAt, Status = "WAITING" };

    /// <summary>Links an available copy and starts the reader's pickup window.</summary>
    public void SetReady(int bookCopyId, DateTime holdUntil)
    {
        BookCopyId = bookCopyId;
        ReadyUntil = holdUntil;
        Status = "READY";
    }

    /// <summary>Completes a reservation after the reader receives the held book.</summary>
    public void Complete() => Status = "FULFILLED";
}
