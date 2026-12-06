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

[ApiController, Authorize, Route("api/borrow-requests")]
public class WebBorrowRequestsApiController(IReaderService readers) : ControllerBase
{
    /// <summary>Creates a web borrowing request for an available book.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost] public async Task<ActionResult<OperationResult>> CreateAsync([FromBody] BorrowBookRequest request)
    {
        var requestId = await readers.RequestBorrowAsync(request.BookId, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(OperationResult.Succeeded("Đã ghi nhận yêu cầu mượn.") with { EntityId = requestId });
    }
    /// <summary>Shows the signed-in reader's own request history.</summary>
    [Authorize(Roles = Roles.Reader), HttpGet("mine")] public async Task<ActionResult<List<WebBorrowRequestDto>>> MineAsync()
        => Ok(await readers.BorrowRequestsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)));
    /// <summary>Shows pending and past web requests to staff.</summary>
    [Authorize(Roles = Roles.Staff), HttpGet] public async Task<ActionResult<List<WebBorrowRequestDto>>> GetAsync()
        => Ok(await readers.BorrowRequestsAsync());
    /// <summary>Cancels a request owned by the signed-in reader.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost("{id:int}/cancel")] public async Task<IActionResult> CancelAsync(int id) { await readers.CancelBorrowRequestAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!); return NoContent(); }
    /// <summary>Confirms pickup and creates an official loan at the circulation desk.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{id:int}/confirm")] public async Task<ActionResult<OperationResult>> ConfirmAsync(int id)
    {
        var loanId = await readers.ConfirmBorrowRequestAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(OperationResult.Succeeded("Đã xác nhận yêu cầu mượn.") with { EntityId = loanId });
    }
}
