using Library.Core;
using Library.Desktop.Services;

namespace Library.Desktop.Controls;

/// <summary>Processes web borrowing requests and the reader reservation queue.</summary>
public sealed class UcReservationManagement : UserControl
{
    private readonly TabControl tabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView reservationGrid = new();
    private readonly Label reservationStatus = new() { AutoSize = true, ForeColor = Color.DarkGreen };
    private ReservationApiClient? reservationApi;

    /// <summary>Builds the request queue and reservation queue screens.</summary>
    public UcReservationManagement()
    {
        Dock = DockStyle.Fill;
        ConfigureGrid(reservationGrid);
        tabs.TabPages.Add(BuildQueueTab("Đặt trước", reservationGrid, reservationStatus,
            ("Tải lại", LoadReservationsAsync), ("Giữ sách", HoldSelectedReservationAsync),
            ("Xác nhận lấy / lập phiếu", ConfirmSelectedReservationAsync), ("Hủy yêu cầu", CancelSelectedReservationAsync)));
        tabs.SelectedIndexChanged += async (_, _) => await Ui.RunAsync(this, LoadReservationsAsync, reservationStatus);
        Controls.Add(tabs);
    }

    /// <summary>Connects both queues to the authenticated desktop API session.</summary>
    internal void Connect(ReservationApiClient client) => reservationApi = client;

    /// <summary>Loads the queue displayed on the currently selected tab.</summary>
    internal Task RefreshCurrentQueueAsync() => LoadReservationsAsync();

    /// <summary>Loads current and past reservation queue entries.</summary>
    private async Task LoadReservationsAsync()
    {
        reservationGrid.DataSource = await (reservationApi ?? throw new InvalidOperationException("Chưa kết nối ReservationApiClient."))
            .GetReservationsAsync();
        reservationStatus.Text = "Đã tải danh sách đặt trước.";
    }

    /// <summary>Assigns an available copy to the selected waiting reservation.</summary>
    private async Task HoldSelectedReservationAsync()
    {
        var reservation = SelectedReservation();
        await (reservationApi ?? throw new InvalidOperationException("Chưa kết nối ReservationApiClient."))
            .MarkReadyAsync(reservation.Id);
        await LoadReservationsAsync();
    }

    /// <summary>Confirms that the reader collected the held copy and creates a loan.</summary>
    private async Task ConfirmSelectedReservationAsync()
    {
        var reservation = SelectedReservation();
        await (reservationApi ?? throw new InvalidOperationException("Chưa kết nối ReservationApiClient."))
            .PostAsync(reservation.Id);
        await LoadReservationsAsync();
    }

    /// <summary>Cancels the selected reservation after a staff request.</summary>
    private async Task CancelSelectedReservationAsync()
    {
        var reservation = SelectedReservation();
        await (reservationApi ?? throw new InvalidOperationException("Chưa kết nối ReservationApiClient."))
            .CancelForStaffAsync(reservation.Id);
        await LoadReservationsAsync();
    }

    /// <summary>Returns the selected reservation or reports that the user must select one.</summary>
    private ReservationDto SelectedReservation()
        => reservationGrid.CurrentRow?.DataBoundItem as ReservationDto
            ?? throw new InvalidOperationException("Chọn yêu cầu đặt trước.");

    /// <summary>Builds one tab containing a queue table, action row, and operation status.</summary>
    private TabPage BuildQueueTab(string title, DataGridView grid, Label status,
        params (string Caption, Func<Task> Action)[] commands)
    {
        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(10) };
        foreach (var (caption, action) in commands)
        {
            var button = new Button { Text = caption, AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
            button.Click += async (_, _) => await Ui.RunAsync(this, action, status);
            actions.Controls.Add(button);
        }
        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(grid, 0, 1);
        layout.Controls.Add(status, 0, 2);
        var page = new TabPage(title);
        page.Controls.Add(layout);
        return page;
    }

    /// <summary>Configures a read-only table for queue data.</summary>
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
