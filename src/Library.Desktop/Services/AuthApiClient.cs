using Library.Core;

namespace Library.Desktop.Services;

/// <summary>Runs the Windows Forms JWT login flow through the authentication API.</summary>
public sealed class AuthApiClient(LibraryApiClient api) : ApiClientBase(api)
{
    /// <summary>Sets the server address entered on the login screen.</summary>
    public void SetBaseUrl(string url) => Api.SetBaseUrl(url);

    /// <summary>Authenticates the desktop user and returns the signed-in profile and role.</summary>
    public async Task<AuthResult> LoginAsync(string userNameOrEmail, string password)
    {
        await Api.LoginAsync(userNameOrEmail, password);
        var user = Api.CurrentUser
            ?? throw new InvalidOperationException("Máy chủ không trả về hồ sơ người dùng.");
        return new AuthResult(true, user.Id, user.Role, Api.AccessToken, null, "Đăng nhập thành công.");
    }

    /// <summary>Clears the local JWT session when the desktop user signs out.</summary>
    public void Logout() => Api.Logout();
}
