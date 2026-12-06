using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Provides typed access to staff accounts and role administration.</summary>
public sealed class StaffApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Returns the currently signed-in user's role for screen-level affordances.</summary>
    public UserDto? CurrentUser => Api.CurrentUser;

    /// <summary>Searches accounts by role and query using the staff API route.</summary>
    public Task<PagedResult<UserDto>> SearchUsersAsync(string? query, string? role = null, int page = 1)
    {
        var rolePart = string.IsNullOrWhiteSpace(role) ? "" : $"&role={Uri.EscapeDataString(role)}";
        return Api.GetAsync<PagedResult<UserDto>>($"api/staff?q={Uri.EscapeDataString(query?.Trim() ?? "")}{rolePart}&page={Math.Max(1, page)}");
    }

    /// <summary>Creates a staff or reader account from the management form.</summary>
    public async Task<OperationResult> CreateStaffAsync(StaffVm request)
        => ReadResult<OperationResult>(await Api.SaveAsync("api/staff", request));

    /// <summary>Updates one account through the staff API route.</summary>
    public async Task<OperationResult> UpdateStaffAsync(string accountId, UserUpdate request)
    {
        await Api.SaveAsync($"api/staff/{Uri.EscapeDataString(accountId)}", request, update: true);
        return OperationResult.Succeeded("Thông tin tài khoản đã được cập nhật.");
    }

    /// <summary>Resets an account password after the API verifies the Manager role.</summary>
    public async Task<OperationResult> ResetPasswordAsync(string accountId, ResetPasswordRequest request)
    {
        await Api.PostAsync($"api/staff/{Uri.EscapeDataString(accountId)}/password", request);
        return OperationResult.Succeeded("Đã đặt lại mật khẩu.");
    }
}
