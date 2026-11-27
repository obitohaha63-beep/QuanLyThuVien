using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
namespace Library.Server.Controllers;

[ApiController, Authorize(Roles = Roles.Staff), Route("api/book-images")]
public class BookImagesApiController(IWebHostEnvironment environment) : ControllerBase
{
    [HttpPost, RequestSizeLimit(5_000_000)]
    /// <summary>Lưu ảnh bìa sách được tải lên và trả về đường dẫn dùng trên Web.</summary>
    public async Task<IActionResult> Upload(IFormFile file)
    {
        if (file == null || file.Length == 0 || file.Length > 5_000_000)
            return BadRequest(new { message = "Chọn ảnh hợp lệ có dung lượng tối đa 5 MB." });
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        var allowed = new Dictionary<string, string>
        {
            [".jpg"] = "image/jpeg", [".jpeg"] = "image/jpeg", [".png"] = "image/png",
            [".gif"] = "image/gif", [".webp"] = "image/webp"
        };
        if (!allowed.TryGetValue(extension, out var contentType) || file.ContentType != contentType)
            return BadRequest(new { message = "Chỉ nhận ảnh JPG, PNG, GIF hoặc WebP." });
        var folder = Path.Combine(environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), "images", "books");
        Directory.CreateDirectory(folder);
        var safeName = $"{Guid.NewGuid():N}{extension}";
        var destination = Path.Combine(folder, safeName);
        await using (var output = System.IO.File.Create(destination))
            await file.CopyToAsync(output);
        return Ok(new { imagePath = $"images/books/{safeName}" });
    }
}
