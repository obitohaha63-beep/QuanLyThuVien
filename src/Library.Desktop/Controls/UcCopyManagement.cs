using Library.Core;
using Library.Desktop.Services;
namespace Library.Desktop.Controls;
public partial class UcCopyManagement : UserControl
{
    private CopyApiClient? copiesApi;
    private BookApiClient? booksApi;
    private int page = 1;
    private int? selectedId;
    private bool ready;
    private bool fillingForm;
    private sealed record BookChoice(int Id, string Title)
    {
        public string DisplayText => $"{Title} (ID {Id})";
    }

    public UcCopyManagement() { InitializeComponent(); }
    internal void Connect(CopyApiClient copiesClient, BookApiClient booksClient)
    {
        copiesApi = copiesClient;
        booksApi = booksClient;
    }
    private void UcCopyManagement_Load(object? sender, EventArgs e)
    {
        ready = true;
        prevButton.Enabled = false;
        nextButton.Enabled = false;
        stateCombo.Enabled = false; // New copies always start AVAILABLE.
        quantityLabel.Visible = false;
        quantityBox.Visible = false;
        statusLabel.Text = "Tìm bản sao để sửa, hoặc bấm Tạo bản sao mới rồi chọn đầu sách theo tên.";
    }
    private async Task LoadAsync()
    {
        await LoadBookChoicesAsync();
        var rows = await (copiesApi ?? throw new InvalidOperationException("Chưa kết nối CopyApiClient."))
            .SearchCopiesAsync(searchBox.Text, page);
        grid.DataSource = rows.Items;
        pageLabel.Text = $"Trang {page} · {rows.Total} bản sao";
        prevButton.Enabled = page > 1;
        nextButton.Enabled = page * rows.Size < rows.Total;
    }

    /// <summary>Loads every catalog page so staff can select a book by its title when adding copies.</summary>
    private async Task LoadBookChoicesAsync()
    {
        var client = copiesApi ?? throw new InvalidOperationException("Chưa kết nối CopyApiClient.");
        var books = new List<BookDto>();
        var pageNumber = 1;
        var total = 0;
        do
        {
            var pageResult = await client.SearchBooksAsync(pageNumber);
            books.AddRange(pageResult.Items);
            total = pageResult.Total;
            if (pageResult.Items.Count == 0) break;
            pageNumber++;
        } while (books.Count < total);

        var selectedBookId = bookCombo.SelectedValue is int id ? id : (int?)null;
        var choices = books.Select(book => new BookChoice(book.Id, book.Title)).ToList();
        fillingForm = true;
        try
        {
            bookCombo.DataSource = choices;
            bookCombo.DisplayMember = nameof(BookChoice.DisplayText);
            bookCombo.ValueMember = nameof(BookChoice.Id);
            if (selectedBookId.HasValue && choices.Any(book => book.Id == selectedBookId.Value))
                bookCombo.SelectedValue = selectedBookId.Value;
            else
                bookCombo.SelectedIndex = -1;
        }
        finally { fillingForm = false; }
    }
    private async void searchButton_Click(object? sender, EventArgs e)
    {
        page = 1;
        await Ui.RunAsync(this, LoadAsync, statusLabel);
    }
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
    private void grid_SelectionChanged(object? sender, EventArgs e) => ShowSelectedCopy();
    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) ShowSelectedCopy();
    }
    private void ShowSelectedCopy()
    {
        if (!ready || grid.CurrentRow?.DataBoundItem is not CopyDto copy) return;
        fillingForm = true;
        selectedId = copy.Id;
        quantityLabel.Visible = false;
        quantityBox.Visible = false;
        codeLabel.Visible = true;
        codeBox.Visible = true;
        if (bookCombo.DataSource is not null)
            bookCombo.SelectedValue = copy.BookId;
        bookCombo.Enabled = false;
        codeBox.Text = copy.Code;
        locationBox.Text = copy.Location;
        stateCombo.SelectedItem = copy.Status;
        codeBox.ReadOnly = true;
        stateCombo.Enabled = copy.Status is not ("ON_LOAN" or "ON_HOLD");
        fillingForm = false;
    }
    private async void newButton_Click(object? sender, EventArgs e)
    {
        PrepareNewCopy();
        await Ui.RunAsync(this, async () =>
        {
            await LoadBookChoicesAsync();
            statusLabel.Text = bookCombo.Items.Count == 0
                ? "Chưa có đầu sách. Hãy tạo sách ở tab Đầu sách trước."
                : "Chọn đầu sách theo tên, nhập số lượng và vị trí kệ rồi bấm Lưu bản sao.";
        }, statusLabel);
    }

    /// <summary>Clears the copy editor and prepares it to create copies for a selected book.</summary>
    private void PrepareNewCopy()
    {
        fillingForm = true;
        selectedId = null;
        bookCombo.Enabled = true;
        bookCombo.SelectedIndex = -1;
        codeBox.ReadOnly = false;
        codeBox.Clear();
        codeLabel.Visible = false;
        codeBox.Visible = false;
        quantityLabel.Visible = true;
        quantityBox.Value = 1;
        quantityBox.Visible = true;
        locationBox.Clear();
        stateCombo.SelectedItem = "AVAILABLE";
        stateCombo.Enabled = false;
        fillingForm = false;
        quantityBox.Focus();
    }
    private async void saveButton_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            var copyClient = copiesApi ?? throw new InvalidOperationException("Chưa kết nối CopyApiClient.");
            if (selectedId.HasValue)
                await copyClient.UpdateCopyAsync(selectedId.Value, new CopyUpdate(locationBox.Text, stateCombo.Text));
            else
            {
                if (bookCombo.SelectedValue is not int bookId)
                    throw new InvalidOperationException("Chọn đầu sách trước khi tạo bản sao.");
                var result = await (booksApi ?? throw new InvalidOperationException("Chưa kết nối BookApiClient."))
                    .AddCopiesAsync(bookId, (int)quantityBox.Value, locationBox.Text);
            }
            await LoadAsync();
        }, statusLabel);
    }

    /// <summary>Deletes a copy only when it has no circulation or reservation history.</summary>
    private async void deleteButton_Click(object? sender, EventArgs e)
    {
        if (selectedId is not int id) { statusLabel.Text = "Hãy chọn bản sao cần xóa."; return; }
        if (MessageBox.Show(this, "Chỉ xóa được bản sao chưa từng được mượn hoặc giữ. Tiếp tục?", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await Ui.RunAsync(this, async () =>
        {
            await (copiesApi ?? throw new InvalidOperationException("Chưa kết nối CopyApiClient.")).DeleteCopyAsync(id);
            selectedId = null;
            await LoadAsync();
        }, statusLabel);
    }
    private void ShowEditHint(string hint)
    {
        if (ready && !fillingForm) Ui.InputChanged(statusLabel, hint);
    }
    private void searchBox_TextChanged(object? sender, EventArgs e)
    {
        if (!ready) return;
        page = 1;
        prevButton.Enabled = false;
        nextButton.Enabled = false;
        statusLabel.Text = "Nhấn Tìm hoặc Enter để áp dụng từ khóa mới.";
    }
    private void searchBox_KeyDown(object? sender, KeyEventArgs e) => Ui.SearchOnEnter(e, searchButton);
    /// <summary>Explains that a selected catalog title will be used for the new copy batch.</summary>
    private void bookCombo_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!fillingForm && selectedId == null && bookCombo.SelectedItem is BookChoice choice)
            ShowEditHint($"Đã chọn {choice.Title} · ID {choice.Id}. Mã vạch sẽ được server tạo khi lưu.");
    }
    private void codeBox_TextChanged(object? sender, EventArgs e) => ShowEditHint(string.IsNullOrWhiteSpace(codeBox.Text) ? "Để trống để server tự sinh mã vạch; mã đã tạo không được tái sử dụng." : "Mã bản sao phải duy nhất và không đổi sau khi tạo.");
    private void locationBox_TextChanged(object? sender, EventArgs e) => ShowEditHint("Đã thay đổi vị trí/kệ. Bấm Lưu để cập nhật.");
    private void stateCombo_SelectedIndexChanged(object? sender, EventArgs e) => ShowEditHint(stateCombo.Text == "ON_LOAN" ? "ON_LOAN chỉ được thay đổi bằng giao dịch mượn–trả." : "Bấm Lưu để áp dụng trạng thái; server kiểm tra lại điều kiện.");
}
