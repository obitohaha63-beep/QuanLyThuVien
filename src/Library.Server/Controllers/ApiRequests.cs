using System.ComponentModel.DataAnnotations;

namespace Library.Server.Controllers;

public record BorrowBookRequest([param: Range(1, int.MaxValue)] int BookId);
public record ReserveBookRequest([param: Range(1, int.MaxValue)] int BookId);
