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

[ApiController, Authorize(Roles = Roles.Staff), Route("api/readers")]
public class ReadersApiController(IReaderService readers, IFeeService fees) : ControllerBase
{
    /// <summary>Searches reader profiles for the desktop account-management screen.</summary>
    [HttpGet] public async Task<ActionResult<PagedResult<ReaderSummaryDto>>> Get(string? q, int page = 1)
    {
        var result = await readers.ReadersAsync(q, page);
        return Ok(new PagedResult<ReaderSummaryDto>(result.Items, result.Total, result.PageNumber, result.Size));
    }
    /// <summary>Updates contact details, card state, or active state for one reader.</summary>
    [HttpPut("{readerProfileId:guid}")] public async Task<IActionResult> Update(Guid readerProfileId, MemberUpdateRequest request) { await readers.UpdateReaderAsync(readerProfileId, request); return NoContent(); }
    /// <summary>Issues or renews a library card for the selected GUID reader profile.</summary>
    [HttpPost("{readerProfileId:guid}/card")] public async Task<ActionResult<ReaderFeeDto>> IssueOrRenewCardAsync(Guid readerProfileId, [FromBody] CreateAnnualFeeRequest request)
    {
        var fee = await fees.CreateAnnualFeeAsync(readerProfileId, request.Years);
        return Ok(new ReaderFeeDto(fee.Id, fee.ReaderId, "", fee.StartYear, fee.Years,
            fee.CalculateAmount(), fee.Paid, fee.CreatedAt, fee.PaidAt));
    }
}
