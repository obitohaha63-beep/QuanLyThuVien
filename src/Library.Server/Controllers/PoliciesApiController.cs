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

[ApiController, Authorize(Roles = Roles.Manager), Route("api/policy"), Route("api/policies")]
public class PoliciesApiController(IPolicyService policy) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<PolicyVm>> Get()
    {
        var current = await policy.GetCurrentPolicyAsync();
        var viewModel = new PolicyVm(current.MaxLoans, current.LoanDays, current.BlockIfOverdue,
            current.MaxRenewals, current.RenewalDays, current.HoldHours, current.CardYears,
            current.AnnualReaderFee, current.LateFinePerDay, current.DamagedFineRate,
            current.LostFineRate, current.ReservationLimit)
        { Id = current.Id, CreatedAt = current.CreatedAt };
        return Ok(viewModel);
    }
    [HttpPost] public async Task<ActionResult<OperationResult>> UpdatePolicyAsync([FromBody] PolicyVm model)
    {
        var result = await policy.UpdatePolicyAsync(model);
        return result.Success ? Ok(result) : BadRequest(result);
    }
}
