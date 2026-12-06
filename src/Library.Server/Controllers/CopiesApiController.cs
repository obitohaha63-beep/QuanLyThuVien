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

[ApiController, Authorize(Roles = Roles.Staff), Route("api/books/copies"), Route("api/copies")]
public class CopiesApiController(IBookService books) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<PagedResult<CopyDto>>> Get(int? bookId, string? q, int page = 1)
    {
        return Ok(await books.SearchCopiesAsync(bookId, q, page));
    }
    /// <summary>Resolves one or more barcodes into database IDs for the typed loan client.</summary>
    [HttpGet("resolve")] public async Task<ActionResult<List<CopyDto>>> Resolve([FromQuery] string[] barcodes)
        => Ok(await books.ResolveCopiesAsync(barcodes));
    [HttpPost] public async Task<ActionResult<OperationResult>> Create([FromBody] CopyRequest request)
    {
        var copyId = await books.CreateCopyAsync(request);
        return Ok(OperationResult.Succeeded("Đã tạo bản sao.") with { EntityId = copyId });
    }
    [HttpPut("{id:int}")] public async Task<IActionResult> Update(int id, [FromBody] CopyUpdate request)
    { await books.UpdateCopyAsync(id, request); return NoContent(); }
    [HttpDelete("{id:int}")] public async Task<IActionResult> Delete(int id)
    { await books.DeleteCopyAsync(id); return NoContent(); }
}
