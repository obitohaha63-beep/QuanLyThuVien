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

[ApiController, Authorize, Route("api/fines")]
public class FinesApiController(IFineService fines) : ControllerBase
{
    /// <summary>Returns fines that belong to the signed-in reader.</summary>
    [Authorize(Roles = Roles.Reader), HttpGet("mine")] public async Task<ActionResult<List<FineDto>>> Mine()
        => Ok(await fines.GetFinesAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)));
    /// <summary>Lists fines in the staff application.</summary>
    [Authorize(Roles = Roles.Staff), HttpGet] public async Task<ActionResult<List<FineDto>>> GetFinesAsync(Guid? readerProfileId = null, string? readerId = null)
        => Ok(readerProfileId.HasValue ? await fines.GetFinesAsync(readerProfileId.Value) : await fines.GetFinesAsync(readerId));
    /// <summary>Creates a fine using the reader, loan item, type, and amount from the request.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost]
    public async Task<ActionResult<FineDto>> CreateFineAsync([FromBody] FineVm request)
    {
        var fine = await fines.CreateFineAsync(request);
        return Ok(new FineDto(fine.Id, fine.ReaderId, "", fine.LoanItemId, fine.Type,
            fine.Amount, fine.Paid, fine.CreatedAt, fine.PaidAt));
    }

    /// <summary>Records fine payment and returns a stable operation result.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{fineId:int}/pay")]
    public async Task<ActionResult<OperationResult>> CollectFineAsync(int fineId, [FromBody] PayFeeDto request)
    {
        var result = await fines.CollectFineAsync(fineId, request.AmountPaid, request.PaidAt);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
