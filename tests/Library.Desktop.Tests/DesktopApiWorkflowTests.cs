using Library.Core;
using Library.Desktop;
using Library.Desktop.Controls;
using Library.Desktop.Services;
using Library.Tests;
using Library.Server.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using System.Net.Http.Json;
using System.Text.Json;

namespace Library.Desktop.Tests;

/// <summary>Cho phép kiểm thử màn hình Desktop với một cơ sở dữ liệu riêng cho xUnit.</summary>
[CollectionDefinition("Desktop SQL", DisableParallelization = true)]
public sealed class DesktopSqlCollection : ICollectionFixture<SqlFixture> { }

/// <summary>Kiểm thử đăng nhập Desktop và luồng chọn đầu sách để tạo bản sao.</summary>
[Collection("Desktop SQL")]
public sealed class DesktopApiWorkflowTests(SqlFixture f)
{
    /// <summary>Ensures the JWT handler has a transport handler before HttpClient sends requests.</summary>
    [Fact, Trait("Desktop", "HTTP handler")]
    public void JwtBearerHandlerHasInnerTransportHandler()
    {
        using var handler = new JwtBearerTokenHandler(() => null);
        Assert.NotNull(handler.InnerHandler);
    }

    /// <summary>Kiểm tra lỗi đăng nhập được giữ trên form, sau đó đăng nhập đúng mở phiên Desktop.</summary>
    [Fact, Trait("Desktop", "Đăng nhập")]
    public void LoginFormKeepsOpenAfterFailureAndClosesAfterSuccess()
    {
        using var http = f.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var api = new LibraryApiClient(http);

        StaTest.Run(() =>
        {
            ApplicationConfiguration.Initialize();
            using var login = new FrmLogin(api);
            login.ShowInTaskbar = false;
            login.Opacity = 0;
            login.Show();
            Application.DoEvents();

            var user = Find<TextBox>(login, "userBox");
            var password = Find<TextBox>(login, "passwordBox");
            var button = Find<Button>(login, "loginButton");
            user.Text = "librarian";
            password.Text = "Wrong@123";
            button.PerformClick();
            PumpUntil(() => button.Enabled, "Đăng nhập sai");
            Assert.Null(api.CurrentUser);
            Assert.Contains("không hợp lệ", Find<Label>(login, "statusLabel").Text, StringComparison.OrdinalIgnoreCase);

            password.Text = "Library@123";
            button.PerformClick();
            PumpUntil(() => api.CurrentUser is not null && !login.Visible, "Đăng nhập đúng");
            Assert.Equal(Roles.Librarian, api.CurrentUser!.Role);
            Assert.Equal(DialogResult.OK, login.DialogResult);
        });
    }

    /// <summary>Thực hiện mượn tại quầy và nhận trả từ giao diện rồi đối chiếu trạng thái trong SQL.</summary>
    [Fact, Trait("Desktop", "Mượn và trả tại quầy")]
    public async Task LibrarianCanBorrowAndReturnFromDesktopScreens()
    {
        var (reader, codes) = await f.ScenarioAsync(2);
        using var http = f.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var api = new LibraryApiClient(http);
        await api.LoginAsync("librarian", "Library@123");

        var readerProfileId = Assert.IsType<Guid>(reader.ProfileId);
        var apiCopy = (await api.GetAsync<List<CopyDto>>($"api/copies/resolve?barcodes={Uri.EscapeDataString(codes[0])}")).Single();
        var apiLoan = await new BorrowApiClient(api).CreateLoanAsync(new CreateLoanDto(readerProfileId, [apiCopy.Id], null));
        Assert.True(apiLoan.Success, $"{apiLoan.ErrorCode}: {apiLoan.Message}");
        var code = codes[1];

        StaTest.Run(() =>
        {
            ApplicationConfiguration.Initialize();
            using var main = new FrmMain(api);
            main.ShowInTaskbar = false;
            main.Opacity = 0;
            main.Show();
            Application.DoEvents();

            var tabs = Find<TabControl>(main, "tabs");
            tabs.SelectedTab = tabs.TabPages["circulationTab"];
            Application.DoEvents();
            var circulation = Find<UcBorrowing>(main, "circulationControl");
            PumpUntil(() => circulation.Enabled, "Tải hàng chờ mượn Web");
            var search = Find<TextBox>(circulation, "readerSearch");
            var searchButton = Find<Button>(circulation, "findButton");
            search.Text = reader.UserName;
            Assert.True(searchButton.Enabled);
            searchButton.PerformClick();
            var circulationStatus = Find<Label>(circulation, "statusLabel");
            PumpUntil(() => circulationStatus.Text.StartsWith("Hoàn tất"), "Tìm độc giả trên màn hình mượn");

            var readerPicker = Find<ComboBox>(circulation, "readerCombo");
            readerPicker.SelectedValue = reader.Id;
            Find<TextBox>(circulation, "codesBox").Text = code;
            var borrowButton = Find<Button>(circulation, "borrowButton");
            Assert.True(borrowButton.Enabled);
            borrowButton.PerformClick();
            PumpUntil(() => circulation.Enabled, "Tạo phiếu mượn tại quầy");
            Assert.True(circulationStatus.Text.StartsWith("Hoàn tất", StringComparison.Ordinal), circulationStatus.Text);

            tabs.SelectedTab = tabs.TabPages["returnTab"];
            Application.DoEvents();
            var returnControl = Find<UserControl>(main, "returnControl");
            Find<TextBox>(returnControl, "barcodeBox").Text = code;
            Find<Button>(returnControl, "confirmButton").PerformClick();
            var returnStatus = Find<Label>(returnControl, "statusLabel");
            PumpUntil(() => returnControl.Enabled, "Nhận trả bản sao tại quầy");
            Assert.True(returnStatus.Text.StartsWith("Hoàn tất", StringComparison.Ordinal), returnStatus.Text);
        });

        await f.WithDbAsync(async db =>
        {
            var item = await db.LoanItems.SingleAsync(row => row.BookCopy.Code == code);
            Assert.Equal("RETURNED", item.Status);
            Assert.NotNull(item.ReturnedAt);
        });
    }

    /// <summary>Kiểm tra sách vừa tạo xuất hiện trong danh sách chọn và có thể thêm bản sao từ Desktop.</summary>
    [Fact, Trait("Desktop", "Đầu sách và bản sao")]
    public async Task NewBookAppearsInCopySelectorAndCanReceiveCopies()
    {
        var metadata = (await f.Manager.GetFromJsonAsync<MetadataDto>("/api/books/metadata"))!;
        var title = "QA Desktop " + Guid.NewGuid().ToString("N")[..8];
        var create = await f.Librarian.PostAsJsonAsync("/api/books", NewBook(title, metadata));
        Assert.True(create.IsSuccessStatusCode, await create.Content.ReadAsStringAsync());
        var result = (await create.Content.ReadFromJsonAsync<OperationResult>())!;
        var bookId = Assert.IsType<int>(result.EntityId);

        using var http = f.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        using var api = new LibraryApiClient(http);
        await api.LoginAsync("librarian", "Library@123");

        StaTest.Run(() =>
        {
            ApplicationConfiguration.Initialize();
            using var main = new FrmMain(api);
            main.ShowInTaskbar = false;
            main.Opacity = 0;
            main.Show();
            Application.DoEvents();

            var tabs = Find<TabControl>(main, "tabs");
            tabs.SelectedTab = tabs.TabPages["copiesTab"];
            Application.DoEvents();
            var copies = Find<UcCopyManagement>(main, "copiesControl");
            Find<Button>(copies, "newButton").PerformClick();
            var status = Find<Label>(copies, "statusLabel");
            PumpUntil(() => status.Text.StartsWith("Hoàn tất"), "Tải danh sách đầu sách");

            var bookPicker = Find<ComboBox>(copies, "bookCombo");
            Assert.Contains(Enumerable.Range(0, bookPicker.Items.Count)
                .Select(index => bookPicker.GetItemText(bookPicker.Items[index])),
                item => item?.Contains(title, StringComparison.Ordinal) == true);
            bookPicker.SelectedValue = bookId;
            Assert.Contains(title, status.Text, StringComparison.Ordinal);
            Find<NumericUpDown>(copies, "quantityBox").Value = 2;
            Find<TextBox>(copies, "locationBox").Text = "Kệ xUnit";

            Find<Button>(copies, "saveButton").PerformClick();
            PumpUntil(() => status.Text.StartsWith("Hoàn tất"), "Lưu hai bản sao");
        });
        var savedCopies = (await f.Librarian.GetFromJsonAsync<Page<CopyDto>>($"/api/copies?bookId={bookId}"))!;
        Assert.Equal(2, savedCopies.Total);
        Assert.All(savedCopies.Items, copy => Assert.Equal("AVAILABLE", copy.Status));
    }

    /// <summary>Tạo dữ liệu đầu sách hợp lệ từ danh mục mà database test đã seed.</summary>
    private static BookRequest NewBook(string title, MetadataDto metadata) => new()
    {
        Title = title,
        Isbn = "978" + DateTime.UtcNow.Ticks.ToString()[^10..],
        Year = 2026,
        CategoryId = metadata.Categories[0].Id,
        PublisherId = metadata.Publishers[0].Id,
        AuthorIds = [metadata.Authors[0].Id]
    };

    /// <summary>Tìm control được đặt tên trong Designer để mô phỏng thao tác người dùng.</summary>
    private static T Find<T>(Control parent, string name) where T : Control
        => parent.Controls.Find(name, true).OfType<T>().Single();

    /// <summary>Chạy message loop ngắn để hoàn tất các event handler async của WinForms.</summary>
    private static void PumpUntil(Func<bool> condition, string action)
    {
        var started = DateTime.UtcNow;
        while (!condition())
        {
            Application.DoEvents();
            Thread.Sleep(10);
            if (DateTime.UtcNow - started > TimeSpan.FromSeconds(15))
                throw new TimeoutException($"Quá thời gian chờ thao tác: {action}.");
        }
    }
}
