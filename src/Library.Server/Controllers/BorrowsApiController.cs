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

/// <summary>Typed API routes for the profile-GUID borrowing sequence in the PRD.</summary>
[ApiController, Route("api/borrows"), Route("api/borrows/loans")]
public class BorrowsApiController(IBorrowService borrowing, IReaderService readers, IStaffService staff) : ControllerBase
{
    /// <summary>Creates a loan from reader/staff profile IDs and selected physical copy IDs.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost]
    public async Task<ActionResult<OperationResult>> CreateLoanAsync([FromBody] CreateLoanDto request)
    {
        var staffProfileId = await staff.GetStaffProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await borrowing.CreateLoanAsync(request.ReaderId, staffProfileId,
            request.CopyIds, request.RequestId);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Returns a book and records the signed-in staff profile as the receiving employee.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("return")]
    public async Task<ActionResult<ReturnResult>> ReturnBookAsync([FromBody] ReturnBookDto request)
    {
        var staffProfileId = await staff.GetStaffProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await borrowing.ReturnBookAsync(request.CopyBarcode, request.Condition, staffProfileId);
        return result.Success ? Ok(result) : NotFound(result);
    }

    /// <summary>Renews an open loan item for the signed-in reader profile.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost("{loanItemId:int}/renew")]
    public async Task<ActionResult<OperationResult>> RenewLoanAsync(int loanItemId)
    {
        var accountId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var readerProfileId = await readers.GetReaderProfileIdAsync(accountId);
        var result = await borrowing.RenewLoanAsync(readerProfileId, loanItemId, isLibrarian: false);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Renews an open loan item for the reader selected by authorized staff.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{loanItemId:int}/renew-for-reader")]
    public async Task<ActionResult<OperationResult>> RenewLoanForReaderAsync(int loanItemId, [FromBody] RenewLoanProfileRequest request)
    {
        var result = await borrowing.RenewLoanAsync(request.ReaderProfileId, loanItemId, isLibrarian: true);
        return result.Success ? Ok(result) : BadRequest(result);
    }

    /// <summary>Returns borrowing history for a selected reader profile or all readers when omitted.</summary>
    [Authorize(Roles = Roles.Staff), HttpGet("history")]
    public async Task<ActionResult<PagedResult<BorrowHistoryVm>>> GetBorrowHistoryAsync(Guid? readerProfileId, bool active = false,
        bool overdue = false, DateOnly? from = null, DateOnly? to = null, int page = 1, string? search = null)
        => Ok(await borrowing.GetBorrowHistoryAsync(readerProfileId, new HistoryFilterVm(active, overdue, from, to, page, search)));

    /// <summary>Returns only the signed-in reader's borrowing history.</summary>
    [Authorize(Roles = Roles.Reader), HttpGet("mine")]
    public async Task<ActionResult<PagedResult<BorrowHistoryVm>>> MineAsync(bool active = false, DateOnly? from = null, DateOnly? to = null, int page = 1)
    {
        var readerProfileId = await readers.GetReaderProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return Ok(await borrowing.GetBorrowHistoryAsync(readerProfileId,
            new HistoryFilterVm(active, false, from, to, page)));
    }
}
