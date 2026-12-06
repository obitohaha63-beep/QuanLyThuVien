using Library.Core;
using Library.Desktop.Services;
namespace Library.Desktop;
public partial class FrmMain : Form
{
    private LibraryApiClient? api;
    private DesktopApiClients? clients;

    public FrmMain() { InitializeComponent(); }
    public FrmMain(LibraryApiClient api) : this()
    {
        this.api = api;
        clients = new DesktopApiClients(api);
        ApplyRolePermissions(api.CurrentUser?.Role ?? string.Empty);
    }

    public FrmMain(LibraryApiClient api, DesktopApiClients clients) : this()
    {
        this.api = api;
        this.clients = clients;
        ApplyRolePermissions(api.CurrentUser?.Role ?? string.Empty);
    }

    /// <summary>Applies the authenticated role to the manager-only navigation tabs.</summary>
    public void ApplyRolePermissions(string role)
    {
        var isManager = string.Equals(role, Roles.Manager, StringComparison.OrdinalIgnoreCase);
        if (!isManager)
        {
            tabs.TabPages.Remove(policyTab);
            tabs.TabPages.Remove(metadataTab);
        }
    }

    private void FrmMain_Load(object? sender, EventArgs e)
    {
        UpdateWindowTitle();
    }

    /// <summary>Closes the authenticated desktop session and returns to the login screen on the next launch.</summary>
    private void logoutButton_Click(object? sender, EventArgs e)
    {
        api?.Dispose();
        Close();
    }

    private void tabs_SelectedIndexChanged(object? sender, EventArgs e)
    {
        UpdateWindowTitle();
    }

    // These events belong to the UserControl instances placed on FrmMain in Designer.
    // To edit events of an input inside a UserControl, open that UserControl's own Designer.
    private void circulationControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) circulationControl.Connect(clients.Borrowing, clients.Staff, clients.Copies);
    }
    private void returnControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) returnControl.Connect(clients.Borrowing);
    }
    private void catalogControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) catalogControl.Connect(clients.Books);
    }
    private void copiesControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) copiesControl.Connect(clients.Copies, clients.Books);
    }
    private void accountsControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) accountsControl.Connect(clients.Staff);
    }
    private void readerManagementControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) readerManagementControl.Connect(clients.Readers, clients.Fees,
            clients.Fines, clients.Reservations, clients.Reports);
    }
    private void historyControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) historyControl.Connect(clients.Borrowing);
    }
    private void metadataControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null) metadataControl.Connect(clients.Metadata);
    }
    private void policyControl_Load(object? sender, EventArgs e)
    {
        if (clients is not null && api?.CurrentUser?.Role == Roles.Manager)
            policyControl.Connect(clients.Policies);
    }

    private void UpdateWindowTitle()
    {
        Text = $"Thư viện Đại học · {tabs.SelectedTab?.Text ?? "Bàn làm việc"}";
        if (api?.CurrentUser is { } user)
            welcomeLabel.Text = $"Xin chào, {user.FullName} · {user.Role} · {tabs.SelectedTab?.Text}";
    }
}
