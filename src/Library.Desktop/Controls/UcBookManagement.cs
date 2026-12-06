using Library.Core;
using Library.Desktop.Services;
namespace Library.Desktop.Controls;
public partial class UcBookManagement : UserControl
{
    private BookApiClient? bookApi;
    private int page = 1;
    private int? selectedId;
    private bool ready;
    private bool fillingForm;

    public UcBookManagement() { InitializeComponent(); }
    internal void Connect(BookApiClient client) => bookApi = client;

    private void UcBookManagement_Load(object? sender, EventArgs e)
    {
        ready = true;
        prevButton.Enabled = false;
        nextButton.Enabled = false;
        statusLabel.Text = "Bấm Tải lại sách + danh mục để nạp dữ liệu biên mục và danh sách đầu sách.";
    }

    private async Task LoadAsync()
    {
        var client = bookApi ?? throw new InvalidOperationException("Chưa kết nối BookApiClient.");
        fillingForm = true;
        try
        {
            var meta = await client.GetMetadataAsync();
            categoryList.DataSource = meta.Categories;
            categoryList.DisplayMember = "Name";
            categoryList.ValueMember = "Id";
            Ui.Bind(publisherCombo, meta.Publishers);
            authorsList.DataSource = meta.Authors;
            authorsList.DisplayMember = "Name";
            var rows = await client.SearchBooksAsync(new BookSearchVm(searchBox.Text.Trim(), Page: page));
            grid.DataSource = rows.Items;
            pageLabel.Text = $"Trang {page} · {rows.Total} đầu sách";
            nextButton.Enabled = page * rows.Size < rows.Total;
            prevButton.Enabled = page > 1;
            statusLabel.Text = rows.Total == 0
                ? (string.IsNullOrWhiteSpace(searchBox.Text) ? "Chưa có đầu sách trong danh mục." : "Không tìm thấy đầu sách phù hợp.")
                : $"Đã tải {rows.Items.Count} đầu sách ở trang {page}/{Math.Max(1, (rows.Total + rows.Size - 1) / rows.Size)}.";
        }
        finally { fillingForm = false; }
        ShowSelectedBook();
    }

    private async void loadButton_Click(object? sender, EventArgs e)
    {
        searchBox.Clear();
        page = 1;
        await Ui.RunAsync(this, LoadAsync, statusLabel);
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

    private void grid_SelectionChanged(object? sender, EventArgs e)
    {
        if (!fillingForm) ShowSelectedBook();
    }
    private void grid_CellContentClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex >= 0) ShowSelectedBook();
    }
    private void ShowSelectedBook()
    {
        if (!ready || grid.CurrentRow?.DataBoundItem is not BookDto book) return;
        fillingForm = true;
        try
        {
            selectedId = book.Id;
            titleBox.Text = book.Title;
            isbnBox.Text = book.Isbn;
            yearBox.Text = book.Year.ToString();
            pageCountBox.Value = Math.Clamp(book.PageCount ?? 180, (int)pageCountBox.Minimum, (int)pageCountBox.Maximum);
            languageBox.Text = book.Language;
            imageBox.Text = book.ImagePath;
            descriptionBox.Text = book.Description;
            activeCheck.Checked = book.Active;
            var selectedCategories = book.CategoryIds.Count > 0 ? book.CategoryIds : [book.CategoryId];
            for (var i = 0; i < categoryList.Items.Count; i++)
                categoryList.SetItemChecked(i, selectedCategories.Contains(((NamedDto)categoryList.Items[i]).Id));
            publisherCombo.SelectedValue = book.PublisherId;
            for (var i = 0; i < authorsList.Items.Count; i++)
                authorsList.SetItemChecked(i, book.AuthorIds.Contains(((NamedDto)authorsList.Items[i]).Id));
        }
        finally { fillingForm = false; }
    }

    private void newButton_Click(object? sender, EventArgs e)
    {
        fillingForm = true;
        selectedId = null;
        titleBox.Clear();
        isbnBox.Clear();
        descriptionBox.Clear();
        yearBox.Text = DateTime.Today.Year.ToString();
        pageCountBox.Value = 180;
        languageBox.Text = "Tiếng Việt";
        imageBox.Text = "images/books/default.svg";
        activeCheck.Checked = true;
        for (var i = 0; i < categoryList.Items.Count; i++) categoryList.SetItemChecked(i, false);
        for (var i = 0; i < authorsList.Items.Count; i++) authorsList.SetItemChecked(i, false);
        fillingForm = false;
        statusLabel.Text = "Đang tạo đầu sách mới. Nhập thông tin rồi bấm Lưu sách.";
        titleBox.Focus();
    }

    private async void saveButton_Click(object? sender, EventArgs e)
    {
        await Ui.RunAsync(this, async () =>
        {
            var selectedCategories = categoryList.CheckedItems.Cast<NamedDto>().ToArray();
            var request = new BookVm
            {
                Title = titleBox.Text, Isbn = isbnBox.Text, Year = Ui.Int(yearBox),
                PageCount = (int)pageCountBox.Value, Language = languageBox.Text,
                Description = descriptionBox.Text, ImagePath = imageBox.Text,
                CategoryId = selectedCategories.FirstOrDefault()?.Id ?? 0,
                CategoryIds = selectedCategories.Select(x => x.Id).ToArray(),
                PublisherId = publisherCombo.SelectedValue is int publisher ? publisher : 0,
                AuthorIds = authorsList.CheckedItems.Cast<NamedDto>().Select(x => x.Id).ToArray(),
                Active = activeCheck.Checked
            };
            var books = bookApi ?? throw new InvalidOperationException("Chưa kết nối BookApiClient.");
            var result = selectedId.HasValue
                ? await books.UpdateBookAsync(selectedId.Value, request)
                : await books.AddBookAsync(request);
            if (!result.Success) throw new InvalidOperationException(result.Message);
            searchBox.Text = titleBox.Text.Trim();
            page = 1;
            await LoadAsync();
        }, statusLabel);
    }

    private async void chooseImageButton_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Chọn ảnh bìa sách",
            Filter = "Ảnh sách (*.png;*.jpg;*.jpeg;*.gif;*.webp)|*.png;*.jpg;*.jpeg;*.gif;*.webp",
            CheckFileExists = true
        };
        if (dialog.ShowDialog(this) != DialogResult.OK) return;
        await Ui.RunAsync(this, async () =>
        {
            imageBox.Text = await (bookApi ?? throw new InvalidOperationException("Chưa kết nối BookApiClient."))
                .UploadImageAsync(dialog.FileName);
        }, statusLabel);
    }

    private async void deleteButton_Click(object? sender, EventArgs e)
    {
        if (selectedId is not int id) { statusLabel.Text = "Hãy chọn đầu sách cần xóa."; return; }
        if (MessageBox.Show(this, "Xóa cứng đầu sách khỏi cơ sở dữ liệu? Thao tác không thể hoàn tác.", "Xác nhận xóa", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        await Ui.RunAsync(this, async () =>
        {
            await (bookApi ?? throw new InvalidOperationException("Chưa kết nối BookApiClient.")).DeleteBookAsync(id);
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
        statusLabel.Text = "Nhấn Tìm sách hoặc Enter để áp dụng từ khóa mới.";
    }
    private void searchBox_KeyDown(object? sender, KeyEventArgs e) => Ui.SearchOnEnter(e, searchButton);
    private void titleBox_TextChanged(object? sender, EventArgs e) => ShowEditHint(string.IsNullOrWhiteSpace(titleBox.Text) ? "Tên sách không được để trống." : "Đã thay đổi tên sách. Bấm Lưu để cập nhật.");
    private void isbnBox_TextChanged(object? sender, EventArgs e) => ShowEditHint("ISBN là bắt buộc và không được trùng đầu sách khác.");
    private void yearBox_TextChanged(object? sender, EventArgs e) => ShowEditHint(Ui.Int(yearBox) >= 1400 && Ui.Int(yearBox) <= DateTime.Today.Year + 1 ? "Năm xuất bản hợp lệ. Bấm Lưu để cập nhật." : "Nhập năm xuất bản từ 1400 đến năm sau.");
    private void pageCountBox_ValueChanged(object? sender, EventArgs e) => ShowEditHint("Đã thay đổi số trang. Bấm Lưu để cập nhật.");
    private void languageBox_TextChanged(object? sender, EventArgs e) => ShowEditHint("Đã thay đổi ngôn ngữ sách. Bấm Lưu để cập nhật.");
    private void imageBox_TextChanged(object? sender, EventArgs e) => ShowEditHint(LoanRules.IsRelativeBookImage(imageBox.Text) ? "Đường dẫn ảnh tương đối hợp lệ." : "Ảnh phải có đường dẫn tương đối dạng images/books/ten-anh.svg.");
    private void descriptionBox_TextChanged(object? sender, EventArgs e) => ShowEditHint($"Mô tả: {descriptionBox.TextLength}/4000 ký tự. Bấm Lưu để cập nhật.");
    private void categoryList_ItemCheck(object? sender, ItemCheckEventArgs e)
    {
        var checkedCount = categoryList.CheckedItems.Count;
        if (e.CurrentValue != CheckState.Checked && e.NewValue == CheckState.Checked) checkedCount++;
        if (e.CurrentValue == CheckState.Checked && e.NewValue != CheckState.Checked) checkedCount--;
        ShowEditHint($"Đã chọn {checkedCount} thể loại; có thể gán nhiều thể loại cho đầu sách.");
    }
    private void publisherCombo_SelectedIndexChanged(object? sender, EventArgs e) => ShowEditHint("Đã chọn nhà xuất bản. Bấm Lưu để cập nhật.");
    private void activeCheck_CheckedChanged(object? sender, EventArgs e) => ShowEditHint(activeCheck.Checked ? "Sách sẽ hiển thị trên Web sau khi lưu." : "Sách sẽ ngừng hiển thị sau khi lưu; lịch sử được giữ nguyên.");
    private void authorsList_SelectedIndexChanged(object? sender, EventArgs e) => ShowEditHint("Đánh dấu các tác giả của đầu sách; có thể chọn nhiều tác giả.");
    private void authorsList_ItemCheck(object? sender, ItemCheckEventArgs e)
    {
        var count = authorsList.CheckedItems.Count;
        if (e.CurrentValue != CheckState.Checked && e.NewValue == CheckState.Checked) count++;
        if (e.CurrentValue == CheckState.Checked && e.NewValue != CheckState.Checked) count--;
        ShowEditHint($"Đã chọn {count} tác giả; đầu sách cần ít nhất một tác giả.");
    }
}
