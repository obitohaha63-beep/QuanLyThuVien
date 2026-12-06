namespace Library.Desktop;

static class Program
{
    /// <summary>
    ///  The main entry point for the application.
    /// </summary>
    [STAThread]
    static void Main()
    {
        // To customize application configuration such as set high DPI settings or default font,
        // see https://aka.ms/applicationconfiguration.
        ApplicationConfiguration.Initialize();
        using var api = new Services.LibraryApiClient();
        var clients = new Services.DesktopApiClients(api);
        using var login = new FrmLogin(clients.Auth);
        if (login.ShowDialog() != DialogResult.OK) return;

        try
        {
            Application.Run(new FrmMain(api, clients));
        }
        catch (Exception exception)
        {
            MessageBox.Show(
                $"Đăng nhập thành công nhưng không thể mở màn hình quản trị.\n{exception.Message}",
                "Thư viện",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
        }
    }    
}
