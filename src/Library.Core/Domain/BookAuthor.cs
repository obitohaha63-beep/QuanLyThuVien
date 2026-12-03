namespace Library.Core;

/// <summary>Join entity connecting one book with one author in the catalog.</summary>
public class BookAuthor
{
    /// <summary>Book side of the many-to-many relationship.</summary>
    public int BookId { get; set; }
    /// <summary>Book side of the many-to-many relationship.</summary>
    public Book Book { get; set; } = null!;
    /// <summary>Author side of the many-to-many relationship.</summary>
    public int AuthorId { get; set; }
    /// <summary>Author side of the many-to-many relationship.</summary>
    public Author Author { get; set; } = null!;
}
