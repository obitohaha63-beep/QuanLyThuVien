using System.ComponentModel.DataAnnotations;

namespace Library.Core;

public class Category { public int Id { get; set; } [Required, MaxLength(120)] public string Name { get; set; } = ""; }
