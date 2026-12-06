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

[ApiController, Authorize(Roles = Roles.Staff), Route("api/users"), Route("api/staff")]
public class StaffApiController(IStaffService staff) : ControllerBase
{
    [HttpGet] public async Task<ActionResult<PagedResult<UserDto>>> GetStaffAsync(string? q, string role = Roles.Reader, int page = 1)
    {
        var result = await staff.UsersAsync(q, role, page, User.IsInRole(Roles.Manager));
        return Ok(new PagedResult<UserDto>(result.Items, result.Total, result.PageNumber, result.Size));
    }
    [Authorize(Roles = Roles.Manager), HttpPost]
    /// <summary>Tạo nhân viên từ dữ liệu API sau khi kiểm tra vai trò.</summary>
    public async Task<ActionResult<OperationResult>> CreateStaffAsync([FromBody] StaffVm model)
    {
        var result = await staff.CreateStaffAsync(model);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    [HttpPut("{id}")]
    /// <summary>Cập nhật tài khoản nhân viên được chọn.</summary>
    public async Task<IActionResult> UpdateStaffAsync(string id, UserUpdate model)
    {
        await staff.UpdateStaffAsync(id, model, User.IsInRole(Roles.Manager), User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return NoContent();
    }
    [Authorize(Roles = Roles.Manager), HttpPatch("{id}/role")]
    /// <summary>Cập nhật vai trò Identity của tài khoản được chọn.</summary>
    public async Task<ActionResult<OperationResult>> AssignRoleAsync(string id, [FromBody] StaffRoleRequest request)
    {
        var result = await staff.AssignRoleAsync(id, request.Role);
        return result.Success ? Ok(result) : BadRequest(result);
    }
    [Authorize(Roles = Roles.Manager), HttpPost("{id}/password")] public async Task<IActionResult> ResetPasswordAsync(string id, ResetPasswordRequest request) { await staff.ResetPasswordAsync(id, request.NewPassword, User.IsInRole(Roles.Manager)); return NoContent(); }
}
