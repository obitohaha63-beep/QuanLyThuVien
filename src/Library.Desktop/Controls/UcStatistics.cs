using Library.Core;
using Library.Desktop.Services;

namespace Library.Desktop.Controls;

/// <summary>Displays library statistics and exports CSV or Excel reports.</summary>
public sealed class UcStatistics : UserControl
{
    private readonly CheckBox dateCheck = new() { AutoSize = true, Text = "Khoảng thời gian" };
    private readonly DateTimePicker fromDate = new() { Width = 150, Format = DateTimePickerFormat.Short };
    private readonly DateTimePicker toDate = new() { Width = 150, Format = DateTimePickerFormat.Short };
    private readonly Label dashboard = new() { AutoSize = true, MaximumSize = new Size(1000, 0), Text = "Chọn Tải tổng quan để xem số liệu." };
    private readonly Label status = new() { AutoSize = true, ForeColor = Color.DarkGreen };
    private readonly TabControl reportTabs = new() { Dock = DockStyle.Fill };
    private readonly DataGridView monthlyGrid = CreateGrid();
    private readonly DataGridView topBooksGrid = CreateGrid();
    private readonly DataGridView topReadersGrid = CreateGrid();
    private readonly DataGridView overdueGrid = CreateGrid();
    private ReportApiClient? reportApi;

    /// <summary>Builds the statistics filters, detail tables, and export buttons.</summary>
    public UcStatistics()
    {
        Dock = DockStyle.Fill;
        fromDate.Enabled = false;
        toDate.Enabled = false;
        dateCheck.CheckedChanged += (_, _) =>
        {
            fromDate.Enabled = dateCheck.Checked;
            toDate.Enabled = dateCheck.Checked;
        };
        AddReportTab("Lượt mượn theo tháng", monthlyGrid);
        AddReportTab("Sách mượn nhiều", topBooksGrid);
        AddReportTab("Độc giả mượn nhiều", topReadersGrid);
        AddReportTab("Sách quá hạn", overdueGrid);

        var actions = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true, Padding = new Padding(10) };
        actions.Controls.Add(dateCheck);
        actions.Controls.Add(new Label { Text = "Từ", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        actions.Controls.Add(fromDate);
        actions.Controls.Add(new Label { Text = "Đến", AutoSize = true, Padding = new Padding(0, 7, 0, 0) });
        actions.Controls.Add(toDate);
        actions.Controls.Add(MakeButton("Tải tổng quan", LoadStatisticsAsync));
        actions.Controls.Add(MakeButton("Xuất CSV…", ExportCsvAsync));
        actions.Controls.Add(MakeButton("Xuất Excel…", ExportExcelAsync));

        var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(8) };
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        layout.Controls.Add(actions, 0, 0);
        layout.Controls.Add(dashboard, 0, 1);
        layout.Controls.Add(reportTabs, 0, 2);
        layout.Controls.Add(status, 0, 3);
        Controls.Add(layout);
    }

    /// <summary>Connects the report screen to the authenticated desktop API session.</summary>
    internal void Connect(ReportApiClient client) => reportApi = client;

    /// <summary>Builds the statistics model and displays its summary and detail rows.</summary>
    private async Task<StatisticsVm> BuildLoanStatisticsAsync(DateTime from, DateTime to)
    {
        var result = await (reportApi ?? throw new InvalidOperationException("Chưa kết nối ReportApiClient."))
            .BuildLoanStatisticsAsync(from, to);
        dashboard.Text = FormatDashboard(result.Dashboard);
        monthlyGrid.DataSource = result.Monthly;
        topBooksGrid.DataSource = result.TopBooks;
        topReadersGrid.DataSource = result.TopReaders;
        overdueGrid.DataSource = result.Overdue;
        return result;
    }

    /// <summary>Loads statistics for the selected range after validating its order.</summary>
    private async Task LoadStatisticsAsync()
    {
        var range = SelectedRange();
        await BuildLoanStatisticsAsync(range.From, range.To);
        status.Text = "Đã tải số liệu báo cáo.";
    }

    /// <summary>Downloads a CSV report for the current optional date range.</summary>
    private async Task ExportCsvAsync()
    {
        var range = SelectedRange();
        using var dialog = new SaveFileDialog { Filter = "Tệp CSV (*.csv)|*.csv", FileName = "bao-cao-thu-vien.csv" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var reportClient = reportApi ?? throw new InvalidOperationException("Chưa kết nối ReportApiClient.");
        await File.WriteAllBytesAsync(dialog.FileName, await reportClient.ExportCsvAsync(range.From, range.To));
        status.Text = "Đã xuất báo cáo CSV.";
    }

    /// <summary>Downloads the multi-sheet Excel workbook for the current date range.</summary>
    private async Task ExportExcelAsync()
    {
        var range = SelectedRange();
        using var dialog = new SaveFileDialog { Filter = "Excel Workbook (*.xlsx)|*.xlsx", FileName = "bao-cao-thu-vien.xlsx" };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        var workbook = await (reportApi ?? throw new InvalidOperationException("Chưa kết nối ReportApiClient."))
            .ExportExcelAsync(range.From, range.To);
        await File.WriteAllBytesAsync(dialog.FileName, workbook);
        status.Text = "Đã xuất báo cáo Excel.";
    }

    /// <summary>Returns the selected range, or the full available date range.</summary>
    private (DateTime From, DateTime To) SelectedRange()
    {
        var from = dateCheck.Checked ? fromDate.Value.Date : DateTime.UnixEpoch;
        var to = dateCheck.Checked ? toDate.Value.Date : DateTime.Today;
        if (from.Date > to.Date)
            throw new InvalidOperationException("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        return (from, to);
    }

    /// <summary>Formats the overview values shown above the report tables.</summary>
    private static string FormatDashboard(DashboardDto value)
        => $"Đầu sách: {value.BookCount} · Bản sao: {value.CopyCount} · Độc giả: {value.ReaderCount} · Đang mượn: {value.OnLoanCount}\n" +
           $"Yêu cầu mượn chờ: {value.PendingBorrowRequests} · Đặt trước chờ: {value.WaitingReservations}\n" +
           $"Phạt đã thu / còn nợ: {value.PaidFineTotal:N0} / {value.UnpaidFineTotal:N0} đ · Phí thẻ đã thu / còn nợ: {value.PaidFeeTotal:N0} / {value.UnpaidFeeTotal:N0} đ";

    /// <summary>Adds one read-only table to the report tabs.</summary>
    private void AddReportTab(string title, DataGridView grid)
    {
        ConfigureGrid(grid);
        var page = new TabPage(title);
        page.Controls.Add(grid);
        reportTabs.TabPages.Add(page);
    }

    /// <summary>Creates one reusable report action button.</summary>
    private Button MakeButton(string caption, Func<Task> action)
    {
        var button = new Button { Text = caption, AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
        button.Click += async (_, _) => await Ui.RunAsync(this, action, status);
        return button;
    }

    /// <summary>Creates a report table with the standard read-only settings.</summary>
    private static DataGridView CreateGrid() => new();

    /// <summary>Configures selection, sizing, and read-only behavior on a report table.</summary>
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
