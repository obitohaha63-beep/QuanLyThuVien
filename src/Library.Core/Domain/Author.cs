using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class Author { public int Id { get; set; } [Required, MaxLength(120)] public string Name { get; set; } = ""; public List<Book> Books { get; set; } = []; }
