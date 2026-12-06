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

[ApiController, Route("api/books")]
public class BooksApiController(IBookService catalog) : ControllerBase
{
    /// <summary>Searches the Web catalog from the single filter model in the PRD flow.</summary>
    [HttpGet("search")]
    public async Task<ActionResult<PagedResult<BookListVm>>> SearchBooksAsync([FromQuery] BookSearchVm filter)
        => Ok(await catalog.SearchBooksAsync(filter));

    [HttpGet] public async Task<ActionResult<PagedResult<BookDto>>> Search(string? q, int? category, int? author, int? publisher,
        int? yearFrom, int? yearTo, bool available = false, string? sort = null, int page = 1)
    {
        var result = await catalog.SearchBooksAsync(new BookSearchVm(q, category, author, publisher,
            yearFrom, yearTo, available, sort, Math.Max(1, page)));
        return Ok(new PagedResult<BookDto>(result.Items.Cast<BookDto>().ToList(), result.Total, result.PageNumber, result.Size));
    }
    [HttpGet("{id:int}")] public async Task<ActionResult<BookDetailVm>> GetBookDetailAsync(int id)
    {
        try { return Ok(await catalog.GetBookDetailAsync(id)); }
        catch (BusinessException) { return NotFound(); }
    }
    [HttpGet("metadata")] public async Task<ActionResult<MetadataDto>> Metadata()
        => Ok(await catalog.MetadataAsync());
    [Authorize(Roles = Roles.Staff), HttpPost]
    /// <summary>Kiểm tra dữ liệu đầu sách rồi lưu đầu sách mới.</summary>
    public async Task<ActionResult<OperationResult>> AddBookAsync([FromBody] BookVm model)
    {
        var result = await catalog.AddBookAsync(model);
       if (result.Success)
            return Created($"/api/books/{result.EntityId}", result);
        return result.ErrorCode == "ISBN_EXISTS" ? Conflict(result) : BadRequest(result);
    }
    /// <summary>Adds a batch of copies with server-generated unique barcodes.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{bookId:int}/copies/batch")]
    public async Task<ActionResult<object>> AddCopiesAsync(int bookId, [FromBody] AddCopiesRequest request)
    {
        var created = await catalog.AddCopiesAsync(bookId, request.Quantity, request.Shelf);
        return new { count = created.Count, barcodes = created.Select(x => x.Code).ToArray() };
    }
    [Authorize(Roles = Roles.Staff), HttpPut("{id:int}")]
    /// <summary>Cập nhật thông tin đầu sách đã tồn tại.</summary>
    public async Task<ActionResult<OperationResult>> UpdateBookAsync(int id, [FromBody] BookVm model)
    {
        var result = await catalog.UpdateBookAsync(id, model);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    [Authorize(Roles = Roles.Staff), HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id) { await catalog.DeleteAsync(id); return NoContent(); }
}
