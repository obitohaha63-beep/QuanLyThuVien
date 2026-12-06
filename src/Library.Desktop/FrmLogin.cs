using Library.Desktop.Services;

namespace Library.Desktop;

public partial class FrmLogin : Form
{
    private readonly AuthApiClient? authApi;
    private bool isSigningIn;

    // Visual Studio Designer uses this constructor; no API call is made here.
    public FrmLogin()
    {
        InitializeComponent();
    }

    public FrmLogin(AuthApiClient authApi) : this()
    {
        this.authApi = authApi;
    }

    /// <summary>Preserves the existing form construction point while routing login through AuthApiClient.</summary>
    public FrmLogin(LibraryApiClient api) : this(new AuthApiClient(api)) { }

    // Double-click the form background in Designer to open this Load event.
    private void FrmLogin_Load(object? sender, EventArgs e)
    {
        UpdateInputState();
        userBox.Select();
    }

    // Double-click the username TextBox in Designer to open this event.
    private void userBox_TextChanged(object? sender, EventArgs e)
    {
        UpdateInputState();
    }

    private void passwordBox_TextChanged(object? sender, EventArgs e)
    {
        UpdateInputState();
    }

    private void urlBox_TextChanged(object? sender, EventArgs e)
    {
        UpdateInputState();
    }

    private void UpdateInputState()
    {
        if (isSigningIn) return;

        if (!Uri.TryCreate(urlBox.Text.Trim(), UriKind.Absolute, out var serverUrl)
            || serverUrl.Scheme is not ("http" or "https")
            || string.IsNullOrWhiteSpace(serverUrl.Host))
        {
            loginButton.Enabled = false;
            statusLabel.Text = "Nhập địa chỉ server bắt đầu bằng http:// hoặc https://.";
        }
        else if (string.IsNullOrWhiteSpace(userBox.Text))
        {
            loginButton.Enabled = false;
            statusLabel.Text = "Vui lòng nhập tài khoản.";
        }
        else if (string.IsNullOrWhiteSpace(passwordBox.Text))
        {
            loginButton.Enabled = false;
            statusLabel.Text = "Vui lòng nhập mật khẩu.";
        }
        else
        {
            loginButton.Enabled = true;
            statusLabel.Text = "Nhấn Đăng nhập hoặc Enter để tiếp tục.";
        }
    }

    // Only this Click event starts authentication; typing never sends credentials.
    private async void btnLogin_Click(object? sender, EventArgs e)
    {
        if (isSigningIn) return;
        UpdateInputState();
        if (!loginButton.Enabled) return;
        if (authApi == null)
        {
            statusLabel.Text = "Hãy chạy ứng dụng từ Library.Desktop để kết nối server.";
            return;
        }

        isSigningIn = true;
        loginButton.Enabled = false;
        urlBox.Enabled = false;
        userBox.Enabled = false;
        passwordBox.Enabled = false;
        statusLabel.Text = "Đang đăng nhập…";

        try
        {
            authApi.SetBaseUrl(urlBox.Text.Trim());
            await authApi.LoginAsync(userBox.Text.Trim(), passwordBox.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            statusLabel.Text = ex is HttpRequestException
                ? "Không kết nối được server. Kiểm tra địa chỉ và khởi động Server."
                : ex.Message;
        }
        finally
        {
            isSigningIn = false;
            if (!IsDisposed)
            {
                urlBox.Enabled = true;
                userBox.Enabled = true;
                passwordBox.Enabled = true;
                loginButton.Enabled = true;
            }
        }
    }
}
