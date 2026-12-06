using Library.Core;
using Library.Desktop.Services;

namespace Library.Desktop.Controls;

/// <summary>Issues reader cards and records annual fee payments.</summary>
public sealed class UcFeeManagement : UserControl
{
    private readonly DataGridView feeGrid = new();
    private readonly NumericUpDown yearsInput = new() { Minimum = 1, Maximum = 10, Value = 1, Width = 90 };
    private readonly Label statusLabel = new() { AutoSize = true, ForeColor = Color.DarkGreen };
    private readonly Button createButton = new() { Text = "Tạo phí", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
    private readonly Button collectButton = new() { Text = "Ghi nhận thanh toán", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
    private FeeApiClient? feeApi;
    private Guid? readerProfileId;

    /// <summary>Builds the annual-fee list and its create, pay, and reload actions.</summary>
    public UcFeeManagement()
    {
        Dock = DockStyle.Fill;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(10) };
        actions.Controls.Add(new Label { Text = "Số năm", AutoSize = true, Padding = new Padding(0, 8, 3, 0) });
        actions.Controls.Add(yearsInput);
        createButton.Click += btnCreateAnnualFee_Click;
        collectButton.Click += btnCollectFee_Click;
        var reloadButton = new Button { Text = "Tải lại", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        reloadButton.Click += async (_, _) => await Ui.RunAsync(this, LoadFeesAsync, statusLabel);
        actions.Controls.Add(createButton);
        actions.Controls.Add(collectButton);
        actions.Controls.Add(reloadButton);
        ConfigureGrid(feeGrid);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(feeGrid, 0, 1);
        layout.Controls.Add(statusLabel, 0, 2);
        Controls.Add(layout);
    }

    /// <summary>Connects the screen to the authenticated desktop API session.</summary>
    internal void Connect(FeeApiClient client) => feeApi = client;

    /// <summary>Changes the selected reader and refreshes that reader's fee history.</summary>
    internal void SelectReader(Guid? profileId)
    {
        readerProfileId = profileId;
        _ = Ui.RunAsync(this, LoadFeesAsync, statusLabel);
    }

    /// <summary>Creates an annual fee after a reader profile has been selected.</summary>
    private async Task CreateAnnualFeeAsync(CreateFeeDto request)
    {
        var result = await (feeApi ?? throw new InvalidOperationException("Chưa kết nối FeeApiClient.")).CreateAnnualFeeAsync(request);
        if (request.ReaderId != readerProfileId)
            throw new InvalidOperationException("Độc giả đang chọn đã thay đổi. Hãy tải lại danh sách phí.");
        statusLabel.Text = $"Đã tạo phí #{result.Id}: {result.Amount:N0} đ cho {result.Years} năm.";
        await LoadFeesAsync();
    }

    /// <summary>Records payment of one selected fee using the displayed amount.</summary>
    private async Task RecordPaymentAsync(int feeId, decimal amountPaid, DateTime paidAt)
    {
        var result = await (feeApi ?? throw new InvalidOperationException("Chưa kết nối FeeApiClient."))
            .RecordPaymentAsync(feeId, new PayFeeDto(amountPaid, paidAt));
        if (!result.Success) throw new InvalidOperationException(result.Message);
        statusLabel.Text = result.Message;
        await LoadFeesAsync();
    }

    /// <summary>Creates the annual fee selected in the form.</summary>
    private async Task CreateSelectedFeeAsync()
    {
        if (readerProfileId is not Guid id)
            throw new InvalidOperationException("Chọn độc giả trước khi tạo phí.");
        await CreateAnnualFeeAsync(new CreateFeeDto(id, (int)yearsInput.Value));
    }

    /// <summary>Handles the create-fee button using the selected reader and term.</summary>
    private async void btnCreateAnnualFee_Click(object? sender, EventArgs e)
        => await Ui.RunAsync(this, CreateSelectedFeeAsync, statusLabel);

    /// <summary>Handles the collect-fee button for the selected fee row.</summary>
    private async void btnCollectFee_Click(object? sender, EventArgs e)
        => await Ui.RunAsync(this, PaySelectedFeeAsync, statusLabel);

    /// <summary>Collects the full amount for the selected annual fee.</summary>
    private async Task PaySelectedFeeAsync()
    {
        if (feeGrid.CurrentRow?.DataBoundItem is not ReaderFeeVm fee)
            throw new InvalidOperationException("Chọn khoản phí cần thu.");
        await RecordPaymentAsync(fee.Id, fee.Amount, DateTime.UtcNow);
    }

    /// <summary>Refreshes the selected reader's annual fee list.</summary>
    private async Task LoadFeesAsync()
    {
        if (readerProfileId is not Guid id)
        {
            feeGrid.DataSource = null;
            statusLabel.Text = "Chọn độc giả ở màn hình quản lý độc giả để xem phí.";
            return;
        }
        feeGrid.DataSource = await (feeApi ?? throw new InvalidOperationException("Chưa kết nối FeeApiClient.")).GetReaderFeesAsync(id);
        statusLabel.Text = "Đã tải danh sách phí thẻ.";
    }

    /// <summary>Applies the standard read-only table behavior used by the management screens.</summary>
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
