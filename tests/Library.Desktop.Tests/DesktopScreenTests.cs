using Library.Core;
using Library.Desktop;
using Library.Desktop.Controls;
using System.Runtime.ExceptionServices;

namespace Library.Desktop.Tests;

/// <summary>Kiểm tra giao diện WinForms trên luồng STA như khi ứng dụng chạy thật.</summary>
[Collection("Desktop SQL")]
public sealed class DesktopScreenTests
{
    /// <summary>Đảm bảo các màn hình chính mở được và có thể vẽ ở trạng thái thiết kế.</summary>
    [Fact]
    public void MainAndLoginFormsCanBeCreatedAndPainted()
    {
        StaTest.Run(() =>
        {
            ApplicationConfiguration.Initialize();
            using var main = new FrmMain();
            main.ShowInTaskbar = false;
            main.Opacity = 0;
            main.Show();
            Application.DoEvents();

            var tabs = Find<TabControl>(main, "tabs");
            Assert.True(tabs.TabPages.Count >= 8);
            foreach (TabPage page in tabs.TabPages)
            {
                tabs.SelectedTab = page;
                Application.DoEvents();
                using var bitmap = new Bitmap(main.Width, main.Height);
                main.DrawToBitmap(bitmap, new Rectangle(0, 0, main.Width, main.Height));
            }

            using var login = new FrmLogin();
            login.ShowInTaskbar = false;
            login.Opacity = 0;
            login.Show();
            Application.DoEvents();
            Assert.NotNull(Find<TextBox>(login, "userBox"));
            Assert.NotNull(Find<TextBox>(login, "passwordBox"));
            Assert.NotNull(Find<Button>(login, "loginButton"));
        });
    }

    /// <summary>Kiểm tra nút đăng nhập chỉ mở khi đủ tài khoản, mật khẩu và URL hợp lệ.</summary>
    [Fact]
    public void LoginButtonRequiresCredentialsAndValidServerUrl()
    {
        StaTest.Run(() =>
        {
            ApplicationConfiguration.Initialize();
            using var login = new FrmLogin();
            login.ShowInTaskbar = false;
            login.Opacity = 0;
            login.Show();
            Application.DoEvents();

            var user = Find<TextBox>(login, "userBox");
            var password = Find<TextBox>(login, "passwordBox");
            var url = Find<TextBox>(login, "urlBox");
            var button = Find<Button>(login, "loginButton");

            Assert.False(button.Enabled);
            user.Text = "librarian";
            Assert.False(button.Enabled);
            password.Text = "Library@123";
            Assert.True(button.Enabled);
            url.Text = "not-a-server";
            Assert.False(button.Enabled);
            url.Text = "http://localhost:5080";
            Assert.True(button.Enabled);
            password.Clear();
            Assert.False(button.Enabled);
        });
    }

    /// <summary>Kiểm tra các sự kiện nhập liệu và quy tắc hiển thị trên những màn hình quản trị.</summary>
    [Fact]
    public void ManagementEditorsValidateInputsAndSelections()
    {
        StaTest.Run(() =>
        {
            ApplicationConfiguration.Initialize();
            using var shell = new FrmMain();
            shell.ShowInTaskbar = false;
            shell.Opacity = 0;
            shell.Show();
            Application.DoEvents();
            var tabs = Find<TabControl>(shell, "tabs");

            tabs.SelectedTab = tabs.TabPages["circulationTab"];
            Application.DoEvents();
            var circulation = Find<UcBorrowing>(shell, "circulationControl");
            var borrow = Find<Button>(circulation, "borrowButton");
            Assert.False(borrow.Enabled);
            Find<TextBox>(circulation, "readerSearch").Text = "SV001";
            var readerCombo = Find<ComboBox>(circulation, "readerCombo");
            readerCombo.DisplayMember = "UserName";
            readerCombo.DataSource = new List<UserDto> { new("r1", "SV001", "Bạn đọc mẫu", Roles.Reader, true) };
            var codeEntry = Find<TextBox>(circulation, "codesBox");
            codeEntry.Text = "CP001";
            Assert.True(borrow.Enabled);
            codeEntry.Text = "CP001, CP001";
            Assert.False(borrow.Enabled);
            Assert.Contains("lặp mã", Find<Label>(circulation, "statusLabel").Text, StringComparison.Ordinal);
            codeEntry.Text = "CP001";
            Assert.True(borrow.Enabled);
            Find<TextBox>(circulation, "readerSearch").Text = "SV002";
            Assert.False(borrow.Enabled);
            Assert.Null(readerCombo.SelectedItem);

            tabs.SelectedTab = tabs.TabPages["returnTab"];
            Application.DoEvents();
            var returnControl = Find<UserControl>(shell, "returnControl");
            var returnButton = Find<Button>(returnControl, "confirmButton");
            Assert.False(returnButton.Enabled);
            Find<TextBox>(returnControl, "barcodeBox").Text = "CP001";
            Assert.True(returnButton.Enabled);
            Find<TextBox>(returnControl, "barcodeBox").Clear();
            Assert.False(returnButton.Enabled);

            tabs.SelectedTab = tabs.TabPages["catalogTab"];
            Application.DoEvents();
            var catalog = Find<UcBookManagement>(shell, "catalogControl");
            var authors = Find<CheckedListBox>(catalog, "authorsList");
            authors.DataSource = new List<NamedDto> { new(1, "Tác giả mẫu") };
            authors.DisplayMember = "Name";
            var categories = Find<CheckedListBox>(catalog, "categoryList");
            categories.DataSource = new List<NamedDto> { new(1, "Danh mục mẫu") };
            categories.DisplayMember = "Name";
            var publisher = Find<ComboBox>(catalog, "publisherCombo");
            publisher.DataSource = new List<NamedDto> { new(1, "NXB mẫu") };
            publisher.ValueMember = "Id";
            Find<DataGridView>(catalog, "grid").DataSource = new List<BookDto>
            {
                new(1, "Sách mẫu", "9786040000000", 2026, "Mô tả", "images/books/default.svg", 1, "Thể loại", 1, "NXB", [1], "Tác giả mẫu", true, 2, 2)
            };
            Application.DoEvents();
            Assert.Equal("Sách mẫu", Find<TextBox>(catalog, "titleBox").Text);
            Assert.Single(authors.CheckedItems);
            Assert.Single(categories.CheckedItems);
            Find<TextBox>(catalog, "imageBox").Text = "D:/books/a.png";
            Assert.Contains("đường dẫn tương đối", Find<Label>(catalog, "statusLabel").Text);
            Find<Button>(catalog, "newButton").PerformClick();
            Assert.Empty(Find<TextBox>(catalog, "titleBox").Text);
            Assert.Empty(authors.CheckedItems);

            tabs.SelectedTab = tabs.TabPages["copiesTab"];
            Application.DoEvents();
            var copies = Find<UcCopyManagement>(shell, "copiesControl");
            Assert.NotNull(Find<ComboBox>(copies, "bookCombo"));
            Assert.Equal(100, Find<NumericUpDown>(copies, "quantityBox").Maximum);
            Find<DataGridView>(copies, "grid").DataSource = new List<CopyDto> { new(1, 1, "CP001", "Kệ A", "ON_LOAN") };
            Application.DoEvents();
            Assert.True(Find<TextBox>(copies, "codeBox").ReadOnly);
            Assert.False(Find<ComboBox>(copies, "stateCombo").Enabled);
            Find<Button>(copies, "newButton").PerformClick();
            Assert.False(Find<TextBox>(copies, "codeBox").ReadOnly);
            Assert.Equal("AVAILABLE", Find<ComboBox>(copies, "stateCombo").Text);

            tabs.SelectedTab = tabs.TabPages["accountsTab"];
            Application.DoEvents();
            var accounts = Find<UcStaffManagement>(shell, "accountsControl");
            Find<ComboBox>(accounts, "roleCombo").Items.Add(Roles.Reader);
            Find<DataGridView>(accounts, "grid").DataSource = new List<UserDto> { new("r1", "SV001", "Bạn đọc mẫu", Roles.Reader, true) };
            Application.DoEvents();
            Assert.True(Find<TextBox>(accounts, "userBox").ReadOnly);
            Assert.False(Find<TextBox>(accounts, "passwordBox").Enabled);
            Find<Button>(accounts, "newButton").PerformClick();
            Assert.False(Find<TextBox>(accounts, "userBox").ReadOnly);
            Assert.True(Find<TextBox>(accounts, "passwordBox").Enabled);

            tabs.SelectedTab = tabs.TabPages["historyTab"];
            Application.DoEvents();
            var history = Find<UcLoanHistory>(shell, "historyControl");
            var from = Find<DateTimePicker>(history, "fromDate");
            var to = Find<DateTimePicker>(history, "toDate");
            Assert.False(from.Enabled);
            Assert.False(to.Enabled);
            Find<CheckBox>(history, "dateCheck").Checked = true;
            from.Value = DateTime.Today.AddDays(1);
            to.Value = DateTime.Today;
            Assert.False(Find<Button>(history, "searchButton").Enabled);
            to.Value = from.Value.AddDays(1);
            Assert.True(Find<Button>(history, "searchButton").Enabled);

            tabs.SelectedTab = tabs.TabPages["metadataTab"];
            Application.DoEvents();
            var metadata = Find<UserControl>(shell, "metadataControl");
            var save = Find<Button>(metadata, "saveButton");
            Assert.False(save.Enabled);
            Find<TextBox>(metadata, "nameBox").Text = "Danh mục mới";
            Assert.True(save.Enabled);
            Find<ComboBox>(metadata, "kindCombo").SelectedIndex = 1;
            Assert.Empty(Find<TextBox>(metadata, "nameBox").Text);
            Assert.False(save.Enabled);

            tabs.SelectedTab = tabs.TabPages["operationsTab"];
            Application.DoEvents();
            var operations = Find<UcReaderManagement>(shell, "readerManagementControl");
            Find<DataGridView>(operations, "readerGrid").DataSource = new List<ReaderSummaryDto>
            {
                new("reader-1", "SV001", "Bạn đọc mẫu", "reader@example.test", "0901234567", "Địa chỉ",
                    "TV0001", DateOnly.FromDateTime(DateTime.Today.AddYears(1)), false, true)
                { ProfileId = Guid.NewGuid() }
            };
            Application.DoEvents();
            var readerPhone = Find<TextBox>(operations, "phoneBox");
            var saveReader = Find<Button>(operations, "saveReaderButton");
            Assert.True(saveReader.Enabled);
            readerPhone.Text = "09012345";
            Assert.False(saveReader.Enabled);
            Assert.Contains("10 chữ số", Find<Label>(operations, "statusLabel").Text, StringComparison.Ordinal);
            readerPhone.Text = "0901234567";
            Assert.True(saveReader.Enabled);

            tabs.SelectedTab = tabs.TabPages["policyTab"];
            Application.DoEvents();
            var policy = Find<UcPolicyManagement>(shell, "policyControl");
            Find<NumericUpDown>(policy, "daysBox").Value = 21;
            Assert.Contains("21 ngày", Find<Label>(policy, "statusLabel").Text);
            Assert.Contains("Chính sách", shell.Text);
        });
    }

    /// <summary>Tìm một control theo Name để kiểm tra đúng control được WinForms Designer tạo.</summary>
    private static T Find<T>(Control parent, string name) where T : Control
        => parent.Controls.Find(name, true).OfType<T>().Single();
}

/// <summary>Chạy một đoạn kiểm thử đồng bộ trên luồng STA bắt buộc của Windows Forms.</summary>
internal static class StaTest
{
    /// <summary>Chuyển lỗi từ luồng giao diện về luồng xUnit để báo đỏ đúng vị trí.</summary>
    public static void Run(Action action)
    {
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try { action(); }
            catch (Exception exception) { error = exception; }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (error is not null) ExceptionDispatchInfo.Capture(error).Throw();
    }
}
