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

[ApiController, Route("api/auth")]
public class AuthApiController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, IAuthService auth) : ControllerBase
{
    [HttpPost("login")] public async Task<ActionResult<AuthResult>> LoginAsync([FromBody] LoginVm request)
    {
        var result = await auth.AuthenticateAsync(request.UserName, request.Password);
        if (!result.Success || result.UserId is null)
            return Unauthorized(result);
        if (result.Role == Roles.Reader)
            return Unauthorized(new AuthResult(false, result.UserId, result.Role, null,
                "DESKTOP_READER_FORBIDDEN", "Bạn đọc vui lòng sử dụng Website."));
        var user = await users.FindByIdAsync(result.UserId);
        if (user?.Active != true)
            return Unauthorized(new AuthResult(false, null, null, null,
                "INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ."));
        return SignIn(await signIn.CreateUserPrincipalAsync(user), new AuthenticationProperties(), IdentityConstants.BearerScheme);
    }
    [Authorize, HttpGet("me")] public async Task<ActionResult<UserDto>> MeAsync()
    {
        var user = (await users.GetUserAsync(User))!;
        var result = new UserDto(user.Id, user.UserName!, user.FullName,
            (await users.GetRolesAsync(user)).Single(), user.Active);
        return Ok(result);
    }
}
