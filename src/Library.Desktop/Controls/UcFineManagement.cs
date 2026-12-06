using Library.Core;
using Library.Desktop.Services;

namespace Library.Desktop.Controls;

/// <summary>Reviews reader fines and records collection at the circulation desk.</summary>
public sealed class UcFineManagement : UserControl
{
    private readonly DataGridView fineGrid = new();
    private readonly Label statusLabel = new() { AutoSize = true, ForeColor = Color.DarkGreen };
    private FineApiClient? fineApi;
    private Guid? readerProfileId;

    /// <summary>Builds the fine list and its payment and reload actions.</summary>
    public UcFineManagement()
    {
        Dock = DockStyle.Fill;
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(10) };
        actions.Controls.Add(MakeButton("Ghi nhận thanh toán", PaySelectedFineAsync));
        actions.Controls.Add(MakeButton("Tải lại", LoadFinesAsync));
        ConfigureGrid(fineGrid);
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(fineGrid, 0, 1);
        layout.Controls.Add(statusLabel, 0, 2);
        Controls.Add(layout);
    }

    /// <summary>Connects the screen to the authenticated desktop API session.</summary>
    internal void Connect(FineApiClient client) => fineApi = client;

    /// <summary>Changes the selected reader and refreshes that reader's fine history.</summary>
    internal void SelectReader(Guid? profileId)
    {
        readerProfileId = profileId;
        _ = Ui.RunAsync(this, LoadFinesAsync, statusLabel);
    }

    /// <summary>Loads the selected reader's fines, or the complete staff list if no reader is selected.</summary>
    private Task<List<FineDto>> GetReaderFinesAsync(Guid profileId)
        => (fineApi ?? throw new InvalidOperationException("Chưa kết nối FineApiClient.")).GetFinesAsync(profileId);

    /// <summary>Collects the full amount for the selected fine.</summary>
    private async Task CollectFineAsync(int fineId, decimal amountPaid, DateTime paidAt)
    {
        var result = await (fineApi ?? throw new InvalidOperationException("Chưa kết nối FineApiClient."))
            .CollectFineAsync(fineId, amountPaid, paidAt);
        if (!result.Success) throw new InvalidOperationException(result.Message);
        statusLabel.Text = result.Message;
        await LoadFinesAsync();
    }

    /// <summary>Collects the selected fine and displays its refreshed payment state.</summary>
    private async Task PaySelectedFineAsync()
    {
        if (fineGrid.CurrentRow?.DataBoundItem is not FineDto fine)
            throw new InvalidOperationException("Chọn khoản phạt cần thu.");
        await CollectFineAsync(fine.Id, fine.Amount, DateTime.UtcNow);
    }

    /// <summary>Refreshes the selected reader's fines or all fines when the filter is empty.</summary>
    private async Task LoadFinesAsync()
    {
        var fines = await GetReaderFinesAsync(readerProfileId ?? Guid.Empty);
        fineGrid.DataSource = fines;
        statusLabel.Text = readerProfileId.HasValue
            ? $"Đã tải {fines.Count} khoản phạt của độc giả đang chọn."
            : $"Đã tải {fines.Count} khoản phạt của tất cả độc giả.";
    }

    /// <summary>Builds one reusable action button for a fine screen operation.</summary>
    private Button MakeButton(string caption, Func<Task> action)
    {
        var button = new Button { Text = caption, AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        button.Click += async (_, _) => await Ui.RunAsync(button, action, statusLabel);
        return button;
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
