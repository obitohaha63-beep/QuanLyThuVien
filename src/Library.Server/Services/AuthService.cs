using Library.Core;
using Library.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Library.Server.Services;

/// <summary>Coordinates public registration with Identity-backed account creation.</summary>
public sealed class AuthService(LibraryDbContext db, UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn) : IAuthService
{
    /// <summary>Creates the account and reader profile submitted by the PRD registration form.</summary>
    public async Task<OperationResult> RegisterReaderAsync(RegisterVm model)
    {
        InputValidation.EnsureValid(model);
        var email = model.Email.Trim();
        if (await db.EmailExistsAsync(email))
            return OperationResult.Failed("EMAIL_EXISTS", "Email đã được sử dụng.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            FullName = model.FullName.Trim(),
            PhoneNumber = model.PhoneNumber.Trim(),
            Address = model.Address.Trim(),
            Active = true
        };

        var created = await users.CreateAsync(user, model.Password);
        if (!created.Succeeded)
            return OperationResult.Failed("IDENTITY_VALIDATION", string.Join(" ", created.Errors.Select(error => error.Description)));

        var assigned = await users.AddToRoleAsync(user, Roles.Reader);
        if (!assigned.Succeeded)
        {
            await users.DeleteAsync(user);
            return OperationResult.Failed("ROLE_ASSIGNMENT", string.Join(" ", assigned.Errors.Select(error => error.Description)));
        }

        var profile = Reader.CreatePending(Guid.NewGuid(), model);
        profile.AccountId = user.Id;
        user.CardNumber = profile.CardCode;
        db.Readers.Add(profile);
        var saveResult = await users.UpdateAsync(user);
        if (!saveResult.Succeeded)
            return OperationResult.Failed("IDENTITY_UPDATE", string.Join(" ", saveResult.Errors.Select(error => error.Description)));
        await db.SaveChangesAsync();
        return OperationResult.Succeeded("Đăng ký thành công. Hãy đóng phí thẻ năm tại quầy để kích hoạt quyền mượn.");
    }

    /// <summary>Validates credentials once; the Web and API controllers then issue their own auth scheme.</summary>
    public async Task<AuthResult> AuthenticateAsync(string userNameOrEmail, string password)
    {
        var user = await users.FindByNameAsync(userNameOrEmail);
        if (user is null && userNameOrEmail.Contains('@'))
            user = await users.FindByEmailAsync(userNameOrEmail);
        if (user?.Active != true)
            return new AuthResult(false, null, null, null, "INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.");

        var result = await signIn.CheckPasswordSignInAsync(user, password, lockoutOnFailure: true);
        if (!result.Succeeded)
            return new AuthResult(false, null, null, null, "INVALID_CREDENTIALS", "Thông tin đăng nhập không hợp lệ.");

        var role = (await users.GetRolesAsync(user)).SingleOrDefault();
        return new AuthResult(true, user?.Id, role, null, null, "Đăng nhập thành công.");
    }

    /// <summary>Checks a password for an Identity account as listed in the PRD class dictionary.</summary>
    public Task<bool> CheckPasswordAsync(ApplicationUser user, string password)
        => users.CheckPasswordAsync(user, password);

}

