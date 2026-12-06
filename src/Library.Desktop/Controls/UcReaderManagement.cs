using Library.Core;
using Library.Desktop.Services;

namespace Library.Desktop.Controls;

/// <summary>Manages reader profiles and hosts the related fee, fine, queue, and report screens.</summary>
public sealed class UcReaderManagement : UserControl
{
    private readonly TabControl sections = new() { Dock = DockStyle.Fill };
    private readonly DataGridView readerGrid = new() { Name = "readerGrid" };
    private readonly TextBox searchBox = new() { Width = 250, PlaceholderText = "Tên, email, mã thẻ…" };
    private readonly Button searchButton = new() { Text = "Tìm / tải lại", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
    private readonly TextBox fullName = new() { Name = "fullNameBox", Width = 250, MaxLength = 120 };
    private readonly TextBox phone = new() { Name = "phoneBox", Width = 220, MaxLength = 30 };
    private readonly TextBox address = new() { Name = "addressBox", Width = 310, MaxLength = 300 };
    private readonly Label cardLabel = new() { AutoSize = true, Text = "Mã thẻ: chọn một độc giả" };
    private readonly CheckBox active = new() { AutoSize = true, Text = "Tài khoản hoạt động" };
    private readonly CheckBox cardLocked = new() { AutoSize = true, Text = "Khóa thẻ" };
    private readonly DateTimePicker expiry = new() { Width = 190, Format = DateTimePickerFormat.Short, ShowCheckBox = true, Enabled = false };
    private readonly Label status = new() { Name = "statusLabel", AutoSize = true, ForeColor = Color.DarkGreen };
    private readonly UcFeeManagement feeManagement = new();
    private readonly UcFineManagement fineManagement = new();
    private readonly UcReservationManagement reservationManagement = new();
    private readonly UcStatistics statistics = new();
    private ReaderApiClient? readerApi;
    private Guid? selectedReaderProfileId;
    private Button? saveReaderButton;

    /// <summary>Builds the reader profile page and the reader-related staff work areas.</summary>
    public UcReaderManagement()
    {
        Dock = DockStyle.Fill;
        BackColor = Color.FromArgb(248, 248, 242);
        ConfigureGrid(readerGrid);
        readerGrid.SelectionChanged += readerGrid_SelectionChanged;
        fullName.TextChanged += (_, _) => UpdateProfileInputState();
        phone.TextChanged += (_, _) => UpdateProfileInputState();
        address.TextChanged += (_, _) => UpdateProfileInputState();
        searchBox.KeyDown += searchBox_KeyDown;
        searchButton.Click += async (_, _) => await Ui.RunAsync(this, LoadReadersAsync, status);
        sections.TabPages.Add(BuildReaderPage());
        sections.TabPages.Add(BuildControlPage("Phí thẻ", feeManagement));
        sections.TabPages.Add(BuildControlPage("Tiền phạt", fineManagement));
        sections.TabPages.Add(BuildControlPage("Yêu cầu / Đặt trước", reservationManagement));
        sections.TabPages.Add(BuildControlPage("Thống kê / Báo cáo", statistics));
        sections.SelectedIndexChanged += sections_SelectedIndexChanged;
        Controls.Add(sections);
    }

    /// <summary>Connects the reader and child management screens to the signed-in API client.</summary>
    internal void Connect(ReaderApiClient readerClient, FeeApiClient feeClient, FineApiClient fineClient,
        ReservationApiClient reservationClient, ReportApiClient reportClient)
    {
        readerApi = readerClient;
        feeManagement.Connect(feeClient);
        fineManagement.Connect(fineClient);
        reservationManagement.Connect(reservationClient);
        statistics.Connect(reportClient);
        _ = Ui.RunAsync(this, LoadReadersAsync, status);
    }

    /// <summary>Loads the reader list using the current text search.</summary>
    private async Task LoadReadersAsync()
    {
        var result = await (readerApi ?? throw new InvalidOperationException("Chưa kết nối ReaderApiClient."))
            .SearchReadersAsync(searchBox.Text.Trim());
        readerGrid.DataSource = result.Items;
        status.Text = $"{result.Total} độc giả · chọn một dòng để sửa thông tin và xem các khoản thu.";
    }

    /// <summary>Updates the selected reader's profile and refreshes the dependent fee and fine screens.</summary>
    private void readerGrid_SelectionChanged(object? sender, EventArgs e)
    {
        if (readerGrid.CurrentRow?.DataBoundItem is not ReaderSummaryDto reader) return;
        selectedReaderProfileId = reader.ProfileId == Guid.Empty ? null : reader.ProfileId;
        fullName.Text = reader.FullName;
        phone.Text = reader.PhoneNumber;
        address.Text = reader.Address;
        cardLabel.Text = $"Mã thẻ: {reader.CardNumber}";
        active.Checked = reader.Active;
        cardLocked.Checked = reader.CardLocked;
        expiry.Checked = reader.CardExpiresOn.HasValue;
        if (reader.CardExpiresOn.HasValue)
            expiry.Value = reader.CardExpiresOn.Value.ToDateTime(TimeOnly.MinValue);
        UpdateProfileInputState();
        feeManagement.SelectReader(selectedReaderProfileId);
        fineManagement.SelectReader(selectedReaderProfileId);
    }

    /// <summary>Saves edited contact information and card state for the selected reader.</summary>
    private async Task SaveReaderAsync()
    {
        if (selectedReaderProfileId is not Guid id)
            throw new InvalidOperationException("Chọn độc giả có hồ sơ trước khi lưu.");
        var request = new MemberUpdateRequest(fullName.Text.Trim(), phone.Text.Trim(), address.Text.Trim(),
            active.Checked, cardLocked.Checked);
        InputValidation.EnsureValid(request);
        var result = await (readerApi ?? throw new InvalidOperationException("Chưa kết nối ReaderApiClient."))
            .UpdateReaderAsync(id, request);
        if (!result.Success) throw new InvalidOperationException(result.Message);
        await LoadReadersAsync();
    }

    /// <summary>Blocks saving a reader profile until all editable fields meet the shared API rules.</summary>
    private void UpdateProfileInputState()
    {
        if (saveReaderButton is null) return;
        var request = new MemberUpdateRequest(fullName.Text.Trim(), phone.Text.Trim(), address.Text.Trim(),
            active.Checked, cardLocked.Checked);
        try
        {
            InputValidation.EnsureValid(request);
            saveReaderButton.Enabled = selectedReaderProfileId.HasValue;
        }
        catch (BusinessException error)
        {
            saveReaderButton.Enabled = false;
            if (selectedReaderProfileId.HasValue) status.Text = error.Message;
        }
    }

    /// <summary>Searches on Enter by activating the same command as the search button.</summary>
    private void searchBox_KeyDown(object? sender, KeyEventArgs e) => Ui.SearchOnEnter(e, searchButton);

    /// <summary>Refreshes the currently selected management page when its tab becomes active.</summary>
    private async void sections_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (sections.SelectedIndex == 0)
            await Ui.RunAsync(this, LoadReadersAsync, status);
        else if (sections.SelectedIndex == 2)
            fineManagement.SelectReader(selectedReaderProfileId);
        else if (sections.SelectedIndex == 3)
            await Ui.RunAsync(reservationManagement, reservationManagement.RefreshCurrentQueueAsync, status);
    }

    /// <summary>Builds the reader search, profile editor, and reader table.</summary>
    private TabPage BuildReaderPage()
    {
        var search = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = false, Padding = new Padding(10) };
        search.Controls.Add(new Label { Text = "Tìm độc giả", AutoSize = true, Padding = new Padding(0, 8, 5, 0) });
        search.Controls.Add(searchBox);
        search.Controls.Add(searchButton);

        var profile = BuildProfilePanel();
        // Give the splitter a valid initial width and divider before applying both panel minimum sizes.
        var split = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            Size = new Size(900, 500),
            SplitterDistance = 400,
            Panel1MinSize = 220,
            Panel2MinSize = 320
        };
        split.SizeChanged += (_, _) => SetReaderSplitDistance(split);
        split.Panel1.Controls.Add(readerGrid);
        split.Panel2.Controls.Add(profile);

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(search, 0, 0);
        layout.Controls.Add(split, 0, 1);
        layout.Controls.Add(status, 0, 2);
        var page = new TabPage("Độc giả / Thẻ");
        page.Controls.Add(layout);
        return page;
    }

    /// <summary>Creates the reader contact and card-state fields.</summary>
    private Control BuildProfilePanel()
    {
        var panel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false,
            AutoScroll = true, Padding = new Padding(16)
        };
        panel.Controls.Add(cardLabel);
        AddField(panel, "Họ và tên", fullName);
        AddField(panel, "Điện thoại", phone);
        AddField(panel, "Địa chỉ", address);
        AddField(panel, "Hạn thẻ", expiry);
        panel.Controls.Add(active);
        panel.Controls.Add(cardLocked);
        saveReaderButton = new Button { Name = "saveReaderButton", Text = "Lưu thông tin độc giả", AutoSize = true, Padding = new Padding(8, 4, 8, 4), Enabled = false };
        saveReaderButton.Click += async (_, _) => await Ui.RunAsync(this, SaveReaderAsync, status);
        panel.Controls.Add(saveReaderButton);
        return panel;
    }

    /// <summary>Places a management UserControl inside a titled staff tab.</summary>
    private static TabPage BuildControlPage(string title, Control control)
    {
        var page = new TabPage(title);
        control.Dock = DockStyle.Fill;
        page.Controls.Add(control);
        return page;
    }

    /// <summary>Moves the split divider to a valid position after the window is resized.</summary>
    private static void SetReaderSplitDistance(SplitContainer split)
    {
        var maximum = split.Width - split.SplitterWidth - split.Panel2MinSize;
        if (maximum >= split.Panel1MinSize)
            split.SplitterDistance = Math.Clamp(400, split.Panel1MinSize, maximum);
    }

    /// <summary>Adds a labeled editor row to the reader profile panel.</summary>
    private static void AddField(FlowLayoutPanel panel, string title, Control editor)
    {
        panel.Controls.Add(new Label { Text = title, AutoSize = true, Padding = new Padding(0, 7, 3, 0) });
        panel.Controls.Add(editor);
    }

    /// <summary>Applies standard read-only behavior to the reader search table.</summary>
    private static void ConfigureGrid(DataGridView grid)
    {
        grid.Dock = DockStyle.Fill;
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.DisplayedCells;
        grid.BackgroundColor = Color.White;
        grid.RowHeadersVisible = false;
    }
}
