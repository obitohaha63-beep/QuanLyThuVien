using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class Book
{
    public int Id { get; set; }
    [Required, MaxLength(200)] public string Title { get; set; } = "";
    [Required, MaxLength(20)] public string Isbn { get; set; } = "";
    public int Year { get; set; }
    public int? PageCount { get; set; }
    [MaxLength(60)] public string Language { get; set; } = "Tiếng Việt";
    public string Description { get; set; } = "";
    public string ImagePath { get; set; } = "images/books/default.svg";
    public bool Active { get; set; } = true;
    public int CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public int PublisherId { get; set; }
    public Publisher Publisher { get; set; } = null!;
    public List<Author> Authors { get; set; } = [];
    /// <summary>Join rows used by the class diagram's BookAuthors-to-Author navigation.</summary>
    public List<BookAuthor> BookAuthors { get; set; } = [];
    // Books can belong to more than one category. CategoryId is kept as the primary category for older screens.
    public List<Category> Categories { get; set; } = [];
    public List<BookCopy> Copies { get; set; } = [];
    public List<Review> Reviews { get; set; } = [];

    /// <summary>Builds the editable book fields from the validated catalog request.</summary>
    public static Book CreateFrom(BookRequest request) => new()
    {
        Title = request.Title.Trim(), Isbn = request.Isbn.Trim(), Year = request.Year,
        PageCount = request.PageCount, Language = request.Language.Trim(), Description = request.Description,
        ImagePath = request.ImagePath, CategoryId = request.CategoryId, PublisherId = request.PublisherId,
        Active = request.Active
    };

    /// <summary>Creates a catalog entity from the ViewModel named in the PRD class dictionary.</summary>
    public static Book CreateFrom(BookVm model) => CreateFrom((BookRequest)model);
}
