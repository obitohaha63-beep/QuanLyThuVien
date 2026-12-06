using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class Author
{
    public int Id { get; set; }
    [Required, MaxLength(120)] public string Name { get; set; } = "";
    public List<Book> Books { get; set; } = [];
    /// <summary>Join rows used by catalog queries that include each book's authors.</summary>
    public List<BookAuthor> BookAuthors { get; set; } = [];
}
