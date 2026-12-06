using Library.Core;
using Library.Desktop.Services;
namespace Library.Desktop.Controls;
public partial class UcLoanHistory : UserControl
{
    private BorrowApiClient? borrowApi;
    private int page = 1;
    private bool ready;

    public UcLoanHistory() { InitializeComponent(); }
    internal void Connect(BorrowApiClient client) => borrowApi = client;
    private void UcLoanHistory_Load(object? sender, EventArgs e)
    {
        ready = true;
        UpdateFilters();
    }
    private void UpdateFilters()
    {
        if (!ready) return;
        page = 1;
        prevButton.Enabled = false;
        nextButton.Enabled = false;
        fromDate.Enabled = dateCheck.Checked;
        toDate.Enabled = dateCheck.Checked;
        searchButton.Enabled = !dateCheck.Checked || fromDate.Value.Date <= toDate.Value.Date;
        statusLabel.Text = searchButton.Enabled
            ? "Nhấn Tìm để áp dụng bộ lọc. Quá hạn chỉ tính những bản chưa trả."
            : "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.";
    }
    private void overdueCheck_CheckedChanged(object? sender, EventArgs e) => UpdateFilters();
    private void activeCheck_CheckedChanged(object? sender, EventArgs e) => UpdateFilters();
    private void dateCheck_CheckedChanged(object? sender, EventArgs e) => UpdateFilters();
    private void fromDate_ValueChanged(object? sender, EventArgs e) => UpdateFilters();
    private void toDate_ValueChanged(object? sender, EventArgs e) => UpdateFilters();

    private async Task LoadAsync()
    {
        if (dateCheck.Checked && fromDate.Value.Date > toDate.Value.Date)
            throw new InvalidOperationException("Ngày bắt đầu phải trước hoặc bằng ngày kết thúc.");
        var from = dateCheck.Checked ? DateOnly.FromDateTime(fromDate.Value.Date) : (DateOnly?)null;
        var to = dateCheck.Checked ? DateOnly.FromDateTime(toDate.Value.Date) : (DateOnly?)null;
        var filter = new HistoryFilterVm(activeCheck.Checked, overdueCheck.Checked, from, to, page, searchBox.Text);
        var rows = await (borrowApi ?? throw new InvalidOperationException("Chưa kết nối BorrowApiClient.")).GetBorrowHistoryAsync(null, filter);
        grid.DataSource = rows.Items;
        UpdateSelectedLoanHint();
        pageLabel.Text = $"Trang {page} · {rows.Total} chi tiết";
        prevButton.Enabled = page > 1;
        nextButton.Enabled = page * rows.Size < rows.Total;
    }
    private async void searchButton_Click(object? sender, EventArgs e)
    {
        page = 1;
        await Ui.RunAsync(this, LoadAsync, statusLabel);
    }
    private void searchBox_KeyDown(object? sender, KeyEventArgs e) => Ui.SearchOnEnter(e, searchButton);
    private async void prevButton_Click(object? sender, EventArgs e)
    {
        page = Math.Max(1, page - 1);
        await Ui.RunAsync(this, LoadAsync, statusLabel);
    }
    private async void nextButton_Click(object? sender, EventArgs e)
    {
        page++;
        await Ui.RunAsync(this, LoadAsync, statusLabel);
    }
    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) UpdateSelectedLoanHint();
    }

    /// <summary>Shows the selected loan and enables staff renewal only for an open item.</summary>
    private void UpdateSelectedLoanHint()
    {
        if (grid.CurrentRow?.DataBoundItem is not BorrowHistoryVm loan) { renewButton.Enabled = false; return; }
        statusLabel.Text = $"Phiếu #{loan.LoanId} · {loan.CopyCode} · {loan.ReaderName} · {loan.Status} · Quá hạn {loan.DaysOverdue} ngày.";
        renewButton.Enabled = loan.Status == "ON_LOAN";
    }

    /// <summary>Renews the selected open loan for its reader under the current library policy.</summary>
    private async void renewButton_Click(object? sender, EventArgs e)
    {
        if (grid.CurrentRow?.DataBoundItem is not BorrowHistoryVm loan) { statusLabel.Text = "Chọn sách đang mượn trước."; return; }
        await Ui.RunAsync(this, async () =>
        {
            if (loan.ReaderProfileId == Guid.Empty) throw new InvalidOperationException("Giao dịch này chưa liên kết hồ sơ độc giả GUID.");
            await (borrowApi ?? throw new InvalidOperationException("Chưa kết nối BorrowApiClient.")).RenewLoanAsync(loan.Id, loan.ReaderProfileId);
            await LoadAsync();
        }, statusLabel);
    }
}
