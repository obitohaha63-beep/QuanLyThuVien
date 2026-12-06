using Library.Core;
using Library.Server.Data;
using Library.Server.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
namespace Library.Server.Controllers;

public class AccountController(SignInManager<ApplicationUser> signIn, IReaderService readers, IAuthService auth) : Controller
{
    [HttpGet, ActionName("Login")] public IActionResult LoginAsync() => View(new LoginVm("", ""));
    [HttpPost, ValidateAntiForgeryToken, ActionName("Login")] public async Task<IActionResult> LoginAsync(LoginVm r)
    {
        if (ModelState.IsValid)
        {
            var result = await auth.AuthenticateAsync(r.UserName, r.Password);
            if (result.Success && result.Role == Roles.Reader)
            {
                var signInResult = await signIn.PasswordSignInAsync(r.UserName, r.Password,
                    isPersistent: false, lockoutOnFailure: true);
                if (signInResult.Succeeded)
                {
                    return RedirectToAction("Index", "Catalog");
                }
            }
            if (result.Success && result.Role != Roles.Reader)
                ModelState.AddModelError("", "Nhân viên vui lòng đăng nhập bằng ứng dụng quản trị Windows Forms.");
        }
        if (!ModelState.Values.SelectMany(value => value.Errors).Any())
            ModelState.AddModelError("", "Thông tin đăng nhập không hợp lệ.");
        return View(r);
    }

    [AllowAnonymous, HttpGet] public IActionResult Register() => View(new RegisterVm("", "", "", "", ""));

    [AllowAnonymous, HttpPost, ValidateAntiForgeryToken]
    [ActionName("Register")]
    /// <summary>Kiểm tra form đăng ký và tạo tài khoản độc giả.</summary>
    public async Task<IActionResult> RegisterAsync(RegisterVm request)
    {
        if (!ModelState.IsValid) return View(request);
        try
        {
            var result = await auth.RegisterReaderAsync(request);
            if (!result.Success)
            {
                ModelState.AddModelError("", result.Message);
                return View(request);
            }
            TempData["Success"] = "Đăng ký thành công. Hãy đăng nhập để tiếp tục.";
            return RedirectToAction("Login");
        }
        catch (BusinessException ex) { ModelState.AddModelError("", ex.Message); return View(request); }
    }

    [Authorize(Roles = Roles.Reader), HttpGet, ActionName("Profile")] public async Task<IActionResult> ProfileAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var readerProfileId = await readers.GetReaderProfileIdAsync(id);
        ViewBag.ReaderFees = await readers.GetReaderFeesAsync(readerProfileId);
        ViewBag.Fines = await readers.FinesAsync(id);
        return View(await readers.GetReaderProfileAsync(readerProfileId));
    }

    [Authorize(Roles = Roles.Reader), HttpPost, ValidateAntiForgeryToken]
    [ActionName("UpdateProfile")]
    /// <summary>Nhận thông tin liên hệ và lưu thay đổi của độc giả.</summary>
    public async Task<IActionResult> UpdateProfileAsync(ProfileVm request)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage).FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
                ?? "Thông tin hồ sơ không hợp lệ.";
            return RedirectToAction("Profile");
        }
        try
        {
            var profileId = await readers.GetReaderProfileIdAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
            var result = await readers.UpdateReaderProfileAsync(profileId, request);
            if (!result.Success) TempData["Error"] = result.Message;
            else TempData["Success"] = result.Message;
        }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Profile");
    }

    [Authorize(Roles = Roles.Reader), HttpPost, ValidateAntiForgeryToken]
    /// <summary>Nhận yêu cầu đổi mật khẩu và hiển thị trạng thái xử lý.</summary>
    public async Task<IActionResult> ChangePassword(ChangePasswordRequest request)
    {
        if (!ModelState.IsValid)
        {
            TempData["Error"] = ModelState.Values.SelectMany(value => value.Errors)
                .Select(error => error.ErrorMessage).FirstOrDefault(message => !string.IsNullOrWhiteSpace(message))
                ?? "Thông tin đổi mật khẩu không hợp lệ.";
            return RedirectToAction("Profile");
        }
        try { await readers.ChangePasswordAsync(User.FindFirstValue(ClaimTypes.NameIdentifier)!, request); TempData["Success"] = "Đã đổi mật khẩu. Hãy dùng mật khẩu mới ở lần đăng nhập sau."; }
        catch (BusinessException ex) { TempData["Error"] = ex.Message; }
        return RedirectToAction("Profile");
    }

    [HttpPost, ValidateAntiForgeryToken, ActionName("Logout")] public async Task<IActionResult> LogoutAsync()
    { await signIn.SignOutAsync(); return RedirectToAction("Index", "Catalog"); }
}
