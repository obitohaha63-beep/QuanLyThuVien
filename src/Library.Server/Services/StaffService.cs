using Library.Core;
using Library.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Library.Server.Services;

/// <summary>Manages reader/staff accounts, role assignment, and Manager-only password resets.</summary>
public sealed class StaffService(LibraryDbContext db, UserManager<ApplicationUser> users) : IStaffService
{
    /// <summary>Lists accounts by role and adds the linked profile identifier for the desktop screen.</summary>
    public async Task<Page<UserDto>> UsersAsync(string? query, string role, int page, bool isManager)
    {
        if (role != Roles.Reader && !isManager)
            throw new BusinessException("FORBIDDEN", "Chỉ quản lý được xem nhân viên.");

        page = Math.Max(1, page);
        var accounts = from user in db.Users.AsNoTracking()
                       join userRole in db.UserRoles on user.Id equals userRole.UserId
                       join identityRole in db.Roles on userRole.RoleId equals identityRole.Id
                       where identityRole.Name == role
                           && (query == null || user.Id.Contains(query) || user.UserName!.Contains(query)
                               || user.FullName.Contains(query))
                       orderby user.UserName
                       select new UserDto(user.Id, user.UserName!, user.FullName, identityRole.Name!, user.Active)
                       {
                           Email = user.Email ?? "",
                           PhoneNumber = user.PhoneNumber ?? "",
                           Address = user.Address,
                           CardNumber = user.CardNumber,
                           CardExpiresOn = user.CardExpiresOn,
                           CardLocked = user.CardLocked
                       };
        var total = await accounts.CountAsync();
        var rows = await accounts.Skip((page - 1) * 20).Take(20).ToListAsync();
        var accountIds = rows.Select(row => row.Id).ToArray();
        var profileIds = role == Roles.Reader
            ? await db.Readers.AsNoTracking().Where(reader => accountIds.Contains(reader.AccountId))
                .ToDictionaryAsync(reader => reader.AccountId, reader => (Guid?)reader.Id)
            : await db.StaffProfiles.AsNoTracking().Where(staff => accountIds.Contains(staff.AccountId))
                .ToDictionaryAsync(staff => staff.AccountId, staff => (Guid?)staff.Id);
        return new Page<UserDto>(rows.Select(row => row with
            { ProfileId = profileIds.GetValueOrDefault(row.Id) }).ToList(), total, page, 20);
    }

    /// <summary>Finds the staff profile GUID associated with the signed-in Identity account.</summary>
    public async Task<Guid> GetStaffProfileIdAsync(string accountId)
        => (await db.GetStaffProfileAsync(accountId))?.Id
            ?? throw new BusinessException("STAFF_PROFILE", "Tài khoản chưa có hồ sơ nhân viên.");

    /// <summary>Creates an account and its reader/staff profile from the Manager form.</summary>
    public async Task<OperationResult> CreateStaffAsync(StaffVm model)
    {
        try
        {
            InputValidation.EnsureValid(model);
            var request = new UserRequest(model.UserName, model.FullName, model.Password, model.Role, model.Active)
            {
                Email = model.Email,
                PhoneNumber = model.PhoneNumber
            };
            await CreateAccountAsync(request, isManager: true);
            return OperationResult.Succeeded("Đã tạo tài khoản.");
        }
        catch (BusinessException exception)
        {
            return OperationResult.Fail(exception.Code, exception.Message);
        }
    }

    /// <summary>Updates account details and protects role/history constraints before saving.</summary>
    public async Task UpdateStaffAsync(string accountId, UserUpdate model, bool isManager, string actorId)
    {
        InputValidation.EnsureValid(model);
        var account = await users.FindByIdAsync(accountId)
            ?? throw new BusinessException("NOT_FOUND", "Tài khoản không tồn tại.");
        var oldRoles = await users.GetRolesAsync(account);
        if (!isManager && !oldRoles.Contains(Roles.Reader))
            throw new BusinessException("FORBIDDEN", "Chỉ quản lý được sửa nhân viên.");
        RequireRole(model.Role, isManager);

        if (oldRoles.Contains(Roles.Manager) && model.Role != Roles.Manager
            && (await users.GetUsersInRoleAsync(Roles.Manager)).Count <= 1)
            throw new BusinessException("LAST_MANAGER", "Hệ thống phải luôn có ít nhất một Quản trị viên.");
        if (accountId == actorId && (!model.Active || model.Role != Roles.Manager))
            throw new BusinessException("SELF_UPDATE", "Không được tự khóa hoặc tự hạ quyền quản lý.");
        if (oldRoles.Contains(Roles.Reader) && model.Role != Roles.Reader
            && (await db.Loans.AnyAsync(loan => loan.ReaderId == accountId)
                || await db.ReaderFees.AnyAsync(fee => fee.ReaderId == accountId)
                || await db.Fines.AnyAsync(fine => fine.ReaderId == accountId)
                || await db.Reservations.AnyAsync(reservation => reservation.ReaderId == accountId)
                || await db.Reviews.AnyAsync(review => review.ReaderId == accountId)))
            throw new BusinessException("READER_HISTORY", "Bạn đọc có lịch sử phải giữ vai trò Reader.");
        if ((oldRoles.Contains(Roles.Librarian) || oldRoles.Contains(Roles.Manager))
            && model.Role == Roles.Reader && await db.Loans.AnyAsync(loan => loan.StaffId == accountId))
            throw new BusinessException("STAFF_HISTORY", "Nhân viên có lịch sử giao dịch phải giữ hồ sơ nhân viên.");

        account.FullName = model.FullName.Trim();
        account.Active = model.Active;
        if (!string.IsNullOrWhiteSpace(model.Email) && model.Email.Trim() != account.Email)
            EnsureIdentity(await users.SetEmailAsync(account, model.Email.Trim()));
        if (!string.IsNullOrWhiteSpace(model.PhoneNumber) && model.PhoneNumber.Trim() != account.PhoneNumber)
            EnsureIdentity(await users.SetPhoneNumberAsync(account, model.PhoneNumber.Trim()));
        EnsureIdentity(await users.UpdateAsync(account));
        EnsureIdentity(await users.RemoveFromRolesAsync(account, oldRoles));
        EnsureIdentity(await users.AddToRoleAsync(account, model.Role));

        if (model.Role == Roles.Reader)
        {
            var reader = await db.GetReaderProfileAsync(account.Id);
            if (reader == null)
            {
                if (string.IsNullOrWhiteSpace(account.CardNumber))
                    account.CardNumber = "TV" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant();
                db.Readers.Add(new Reader { AccountId = account.Id, CardCode = account.CardNumber,
                    FullName = account.FullName, Email = account.Email ?? "", Phone = account.PhoneNumber ?? "",
                    Address = account.Address, Active = account.Active });
            }
            else
            {
                reader.FullName = account.FullName;
                reader.Email = account.Email ?? reader.Email;
                reader.Phone = account.PhoneNumber ?? "";
                reader.Active = account.Active;
            }
            var oldStaff = await db.GetStaffProfileAsync(account.Id);
            if (oldStaff != null) db.StaffProfiles.Remove(oldStaff);
        }
        else
        {
            var staff = await db.GetStaffProfileAsync(account.Id);
            if (staff == null)
            {
                staff = Staff.Create();
                staff.AccountId = account.Id;
                db.StaffProfiles.Add(staff);
            }
            staff.FullName = account.FullName;
            staff.Position = model.Role;
            var oldReader = await db.GetReaderProfileAsync(account.Id);
            if (oldReader != null) db.Readers.Remove(oldReader);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Assigns an allowed role through the same history and self-protection checks.</summary>
    public async Task<OperationResult> AssignRoleAsync(string accountId, string role)
    {
        try
        {
            var account = await users.FindByIdAsync(accountId)
                ?? throw new BusinessException("NOT_FOUND", "Không tìm thấy tài khoản.");
            await UpdateStaffAsync(accountId, new UserUpdate(account.FullName, role, account.Active),
                isManager: true, actorId: accountId);
            return OperationResult.Succeeded("Đã cập nhật vai trò.");
        }
        catch (BusinessException exception)
        {
            return OperationResult.Fail(exception.Code, exception.Message);
        }
    }

    /// <summary>Resets a Librarian or Manager password after Manager authorization.</summary>
    public async Task ResetPasswordAsync(string accountId, string newPassword, bool isManager)
    {
        if (!isManager)
            throw new BusinessException("FORBIDDEN", "Chỉ Quản trị viên được đặt lại mật khẩu nhân viên.");
        var account = await users.FindByIdAsync(accountId)
            ?? throw new BusinessException("NOT_FOUND", "Tài khoản không tồn tại.");
        var roles = await users.GetRolesAsync(account);
        if (!roles.Contains(Roles.Librarian) && !roles.Contains(Roles.Manager))
            throw new BusinessException("FORBIDDEN", "Chỉ đặt lại mật khẩu tài khoản nhân viên tại màn hình này.");
        var token = await users.GeneratePasswordResetTokenAsync(account);
        EnsureIdentity(await users.ResetPasswordAsync(account, token, newPassword));
    }

    /// <summary>Creates the Identity user and matching reader or staff profile.</summary>
    private async Task CreateAccountAsync(UserRequest request, bool isManager)
    {
        InputValidation.EnsureValid(request);
        RequireRole(request.Role, isManager);
        var userName = request.UserName.Trim();
        var email = string.IsNullOrWhiteSpace(request.Email)
            ? $"{userName}@library.local" : request.Email.Trim();
        if (await users.FindByEmailAsync(email) != null)
            throw new BusinessException("EMAIL_EXISTS", "Email này đã được sử dụng.");

        var account = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            PhoneNumber = request.PhoneNumber.Trim(),
            FullName = request.FullName.Trim(),
            Active = request.Active,
            CardNumber = request.Role == Roles.Reader
                ? "TV" + Guid.NewGuid().ToString("N")[..18].ToUpperInvariant() : ""
        };
        EnsureIdentity(await users.CreateAsync(account, request.Password));
        EnsureIdentity(await users.AddToRoleAsync(account, request.Role));

        if (request.Role == Roles.Reader)
            db.Readers.Add(new Reader { AccountId = account.Id, CardCode = account.CardNumber,
                FullName = account.FullName, Email = account.Email ?? email,
                Phone = account.PhoneNumber ?? "", Active = account.Active });
        else
        {
            var profile = Staff.Create();
            profile.AccountId = account.Id;
            profile.FullName = account.FullName;
            profile.Position = request.Role;
            db.StaffProfiles.Add(profile);
        }
        await db.SaveChangesAsync();
    }

    /// <summary>Allows Reader accounts to be managed by staff and staff roles to be assigned by Managers.</summary>
    private static void RequireRole(string role, bool isManager)
    {
        if (role == Roles.Reader || isManager && role is Roles.Librarian or Roles.Manager) return;
        throw new BusinessException("FORBIDDEN", "Không có quyền cấp vai trò này.");
    }

    /// <summary>Converts Identity validation failures into a message the screen can show.</summary>
    private static void EnsureIdentity(IdentityResult result)
    {
        if (!result.Succeeded)
            throw new BusinessException("ACCOUNT", string.Join(" ", result.Errors.Select(error => error.Description)));
    }
}
