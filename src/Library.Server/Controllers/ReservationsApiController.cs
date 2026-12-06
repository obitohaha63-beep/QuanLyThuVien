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

[ApiController, Authorize, Route("api/reservations")]
public class ReservationsApiController(IReaderService readers, IReservationService reservations, IStaffService staff) : ControllerBase
{
    /// <summary>Creates a reservation for a book that has no available copy.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost] public async Task<ActionResult<OperationResult>> PlaceReservationAsync([FromBody] ReserveBookRequest request)
    {
        var readerProfileId = await readers.GetReaderProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await reservations.PlaceReservationAsync(readerProfileId, request.BookId);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    /// <summary>Shows the signed-in reader's own reservation history.</summary>
    [Authorize(Roles = Roles.Reader), HttpGet("mine")] public async Task<ActionResult<List<ReservationDto>>> Mine()
        => Ok(await reservations.GetReservationsAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)));
    /// <summary>Lists the queue for staff processing.</summary>
    [Authorize(Roles = Roles.Staff), HttpGet] public async Task<ActionResult<List<ReservationDto>>> GetReservationsAsync()
        => Ok(await reservations.GetReservationsAsync(null));
    /// <summary>Cancels one reservation owned by the signed-in reader.</summary>
    [Authorize(Roles = Roles.Reader), HttpPost("{id:int}/cancel")] public async Task<IActionResult> Cancel(int id) { await readers.CancelReservationAsync(id, User.FindFirstValue(ClaimTypes.NameIdentifier)!); return NoContent(); }
    /// <summary>Holds an available copy for the oldest waiting reader.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{id:int}/hold")] public async Task<IActionResult> MarkReadyAsync(int id) { await reservations.MarkReadyAsync(id); return NoContent(); }
    /// <summary>Confirms that the reader collected the held copy and creates a loan.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("{id:int}/confirm")] public async Task<ActionResult<OperationResult>> MarkPickedUpAsync(int id)
    {
        var staffProfileId = await staff.GetStaffProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var loanId = await reservations.MarkPickedUpAsync(id, staffProfileId);
        return Ok(OperationResult.Succeeded("Đã tạo phiếu mượn.") with { EntityId = loanId });
    }
    /// <summary>Cancels an active reservation at the reader's request.</summary>
    [Authorize(Roles = Roles.Staff), HttpPost("staff/{id:int}/cancel")] public async Task<IActionResult> CancelForStaff(int id) { await readers.CancelReservationForStaffAsync(id); return NoContent(); }
}
