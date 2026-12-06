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

[ApiController, Authorize, Route("api/fees")]
public class FeesApiController(IFeeService fees) : ControllerBase
{
    /// <summary>Returns the signed-in reader's own annual membership fees.</summary>
    [Authorize(Roles = Roles.Reader), HttpGet("mine")] public async Task<ActionResult<List<ReaderFeeVm>>> Mine()
        => Ok(await fees.GetReaderFeesAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)));
    /// <summary>Lists fees for the desktop membership screens.</summary>
    [Authorize(Roles = Roles.Staff), HttpGet] public async Task<ActionResult<List<ReaderFeeVm>>> GetReaderFeesAsync(Guid? readerProfileId = null, string? readerId = null)
        => Ok(readerProfileId.HasValue ? await fees.GetReaderFeesAsync(readerProfileId.Value) : await fees.GetReaderFeesAsync(readerId));
    /// <summary>Creates an annual card fee using the current manager-configured rate.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost]
    public async Task<ActionResult<ReaderFeeDto>> CreateAnnualFeeAsync([FromBody] CreateFeeDto request)
    {
        var fee = await fees.CreateAnnualFeeAsync(request.ReaderId, request.Years);
        return Ok(new ReaderFeeDto(fee.Id, fee.ReaderId, "", fee.StartYear, fee.Years,
            fee.Amount, fee.Paid, fee.CreatedAt, fee.PaidAt));
    }
    /// <summary>Records full payment of one annual card fee.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{feeId:int}/pay")]
    public async Task<ActionResult<OperationResult>> RecordPaymentAsync(int feeId, [FromBody] PayFeeDto request)
    {
        var result = await fees.RecordPaymentAsync(feeId, request.AmountPaid, request.PaidAt);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
