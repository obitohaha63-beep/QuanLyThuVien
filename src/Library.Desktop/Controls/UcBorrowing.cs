using Library.Core;
using Library.Desktop.Services;
namespace Library.Desktop.Controls;
public partial class UcBorrowing : UserControl
{
    private BorrowApiClient? borrowApi;
    private StaffApiClient? staffApi;
    private CopyApiClient? copiesApi;
    private bool ready;
    private readonly TabControl pages = new() { Dock = DockStyle.Fill };
    private readonly DataGridView requestGrid = new();
    private readonly Label requestStatus = new() { AutoSize = true, ForeColor = Color.DarkGreen };

    public UcBorrowing()
    {
        InitializeComponent();
        BuildPages();
    }

    internal void Connect(BorrowApiClient borrowClient, StaffApiClient staffClient, CopyApiClient copyClient)
    {
        borrowApi = borrowClient;
        staffApi = staffClient;
        copiesApi = copyClient;
        _ = Ui.RunAsync(this, LoadBorrowRequestsAsync, requestStatus);
    }

    private void UcBorrowing_Load(object? sender, EventArgs e)
    {
        ready = true;
        UpdateInputState();
    }

    private void readerSearch_TextChanged(object? sender, EventArgs e)
    {
        if (!ready) return;
        // A changed search must not leave the previous reader selected for a loan.
        readerCombo.DataSource = null;
        UpdateInputState();
        statusLabel.Text = "Nhấn Tìm bạn đọc, sau đó chọn đúng tài khoản cần mượn.";
    }

    private void readerCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!ready) return;
        UpdateInputState();
        if (readerCombo.SelectedItem is UserDto reader)
            statusLabel.Text = $"Bạn đọc: {reader.UserName} · {reader.FullName} · {(reader.Active ? "Hoạt động" : "Đã khóa")}.";
    }

    private void codesBox_TextChanged(object? sender, EventArgs e)
    {
        if (!ready) return;
        UpdateInputState();
        if (borrowButton.Enabled)
            statusLabel.Text = "Nhập mã bản sao cách nhau bằng dấu phẩy; server sẽ kiểm tra điều kiện mượn.";
    }

    private void UpdateInputState()
    {
        findButton.Enabled = !string.IsNullOrWhiteSpace(readerSearch.Text);
        var enteredCodes = ReadEnteredCodes();
        var distinctCodes = enteredCodes.Distinct(StringComparer.OrdinalIgnoreCase).Count();
        var codesValid = enteredCodes.Length is >= 1 and <= 100 && distinctCodes == enteredCodes.Length;
        borrowButton.Enabled = readerCombo.SelectedItem is UserDto { Active: true } && codesValid;
        if (enteredCodes.Length > 100)
            statusLabel.Text = "Mỗi phiếu mượn chỉ nhận tối đa 100 mã bản sao.";
        else if (distinctCodes != enteredCodes.Length)
            statusLabel.Text = "Không nhập lặp mã bản sao trong cùng một phiếu mượn.";
        else if (enteredCodes.Length == 0 && !string.IsNullOrWhiteSpace(codesBox.Text))
            statusLabel.Text = "Nhập ít nhất một mã bản sao hợp lệ.";
        else if (readerCombo.SelectedItem is UserDto { Active: false })
            statusLabel.Text = "Tài khoản bạn đọc đã khóa, không thể lập phiếu mượn.";
    }

    /// <summary>Splits copy codes on supported separators and removes only empty entries.</summary>
    private string[] ReadEnteredCodes() => codesBox.Text.Split([',', ';', '\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
        .Select(code => code.Trim()).Where(code => code.Length > 0).ToArray();

    /// <summary>Separates desk loans from the Web request pickup queue in this borrowing control.</summary>
    private void BuildPages()
    {
        var existingControls = Controls.Cast<Control>().ToArray();
        Controls.Clear();
        var deskPage = new TabPage("Mượn tại quầy") { AutoScroll = true };
        deskPage.Controls.AddRange(existingControls);
        pages.TabPages.Add(deskPage);
        pages.TabPages.Add(BuildWebRequestsPage());
        Controls.Add(pages);
    }

    /// <summary>Builds the queue used by staff to confirm Web borrow requests.</summary>
    private TabPage BuildWebRequestsPage()
    {
        requestGrid.Dock = DockStyle.Fill;
        requestGrid.ReadOnly = true;
        requestGrid.AllowUserToAddRows = false;
        requestGrid.AllowUserToDeleteRows = false;
        requestGrid.MultiSelect = false;
        requestGrid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        requestGrid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        requestGrid.BackgroundColor = Color.White;
        requestGrid.RowHeadersVisible = false;

        var refreshButton = new Button { Text = "Tải yêu cầu", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        refreshButton.Click += async (_, _) => await Ui.RunAsync(this, LoadBorrowRequestsAsync, requestStatus);
        var confirmButton = new Button { Text = "Xác nhận giao sách / lập phiếu", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        confirmButton.Click += btnConfirmWebRequest_Click;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(10) };
        actions.Controls.Add(refreshButton);
        actions.Controls.Add(confirmButton);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(requestGrid, 0, 1);
        layout.Controls.Add(requestStatus, 0, 2);
        var page = new TabPage("Yêu cầu mượn Web");
        page.Controls.Add(layout);
        return page;
    }

    /// <summary>Loads pending and completed Web borrowing requests for staff review.</summary>
    private async Task LoadBorrowRequestsAsync()
    {
        requestGrid.DataSource = await (borrowApi ?? throw new InvalidOperationException("Chưa kết nối BorrowApiClient."))
            .GetBorrowRequestsAsync();
        requestStatus.Text = "Đã tải danh sách yêu cầu mượn Web.";
    }

    /// <summary>Confirms the selected Web request through the documented create-loan sequence.</summary>
    private async void btnConfirmWebRequest_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            if (requestGrid.CurrentRow?.DataBoundItem is not WebBorrowRequestDto request)
                throw new InvalidOperationException("Chọn yêu cầu Web cần xác nhận.");
            if (!string.Equals(request.Status, "PENDING", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Chỉ xác nhận yêu cầu đang chờ.");

            var staffClient = staffApi ?? throw new InvalidOperationException("Chưa kết nối StaffApiClient.");
            var borrowClient = borrowApi ?? throw new InvalidOperationException("Chưa kết nối BorrowApiClient.");
            var copyClient = copiesApi ?? throw new InvalidOperationException("Chưa kết nối CopyApiClient.");
            var users = await staffClient.SearchUsersAsync(request.ReaderId, Roles.Reader, 1);
            var reader = users.Items.SingleOrDefault(user => user.Id == request.ReaderId)
                ?? throw new InvalidOperationException("Không tìm thấy hồ sơ độc giả của yêu cầu.");
            var profileId = reader.ProfileId
                ?? throw new InvalidOperationException("Hồ sơ độc giả chưa được đồng bộ.");
            var copies = await copyClient.ResolveBarcodesAsync([request.CopyCode]);
            if (copies.Count != 1)
                throw new InvalidOperationException("Không tìm thấy bản sao được giữ cho yêu cầu này.");

            var result = await borrowClient.CreateLoanAsync(
                new CreateLoanDto(profileId, copies.Select(copy => copy.Id).ToList(), request.Id));
            if (!result.Success) throw new InvalidOperationException(result.Message);
            receiptLabel.Text = $"Đã xác nhận yêu cầu #{request.Id}, tạo phiếu #{result.EntityId}.";
            await LoadBorrowRequestsAsync();
        }, requestStatus);
    }

    private void readerSearch_KeyDown(object? sender, KeyEventArgs e) => Ui.SearchOnEnter(e, findButton);

    private async void findButton_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            var staffClient = staffApi ?? throw new InvalidOperationException("Chưa kết nối StaffApiClient.");
            var rows = await staffClient.SearchUsersAsync(readerSearch.Text.Trim(), Roles.Reader);
            Ui.Bind(readerCombo, rows.Items, "UserName");
            if (rows.Total == 0) throw new InvalidOperationException("Không tìm thấy bạn đọc.");
        }, statusLabel);
        UpdateInputState();
    }

    /// <summary>Creates the official loan after the selected reader and copy codes pass validation.</summary>
    private async void btnCreateLoan_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            var borrowClient = borrowApi ?? throw new InvalidOperationException("Chưa kết nối BorrowApiClient.");
            var copyClient = copiesApi ?? throw new InvalidOperationException("Chưa kết nối CopyApiClient.");
            if (readerCombo.SelectedItem is not UserDto reader)
                throw new InvalidOperationException("Hãy tìm và chọn bạn đọc.");
            var profileId = reader.ProfileId
                ?? throw new InvalidOperationException("Tài khoản này chưa có hồ sơ độc giả.");
            var enteredCodes = ReadEnteredCodes();
            var barcodes = enteredCodes.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            if (barcodes.Length == 0)
                throw new InvalidOperationException("Nhập ít nhất một mã bản sao.");
            if (barcodes.Length != enteredCodes.Length)
                throw new InvalidOperationException("Không nhập lặp mã bản sao trong cùng một phiếu mượn.");

            var copies = await copyClient.ResolveBarcodesAsync(barcodes);
            if (copies.Count != barcodes.Length)
                throw new InvalidOperationException("Không tìm thấy đủ các mã bản sao đã nhập.");

            var result = await borrowClient.CreateLoanAsync(
                new CreateLoanDto(profileId, copies.Select(copy => copy.Id).ToList(), null));
            if (!result.Success)
                throw new InvalidOperationException(result.Message);
            codesBox.Clear();
            receiptLabel.Text = $"Đã tạo phiếu #{result.EntityId}. Làm mới Website để đối chiếu.";
        }, statusLabel);
        UpdateInputState();
    }

}
