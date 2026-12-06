using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Library.Core;

/// <summary>Stores a staff profile separately from its Identity login and role.</summary>
public class Staff
{
    public Guid Id { get; set; } = Guid.NewGuid();
    [NotMapped] public Guid StaffId { get => Id; set => Id = value; }
    [Required, MaxLength(450)] public string AccountId { get; set; } = "";
    [Required, MaxLength(120)] public string FullName { get; set; } = "";
    [Required, MaxLength(40)] public string Position { get; set; } = "Librarian";

    /// <summary>Creates an empty staff profile before its Identity account is linked.</summary>
    public static Staff Create() => new();
}
