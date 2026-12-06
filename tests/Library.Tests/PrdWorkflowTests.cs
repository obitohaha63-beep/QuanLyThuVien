using Library.Core;
using Library.Server.Controllers;
using Library.Server.Data;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Library.Tests;

[Collection("SQL Server")]
public sealed class PrdWorkflowTests(SqlFixture f)
{
    /// <summary>Exercises the public registration, cookie sign-in, profile, and sign-out sequence.</summary>
    [Fact, Trait("PRD", "3.3.1-3.3.3")]
    public async Task ReaderCanRegisterSignInUpdateProfileAndSignOutOnWeb()
    {
        var email = $"reader-{Guid.NewGuid():N}@example.test";
        using var browser = f.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var shortPhone = await PostWebFormAsync(browser, "/Account/Register", "/Account/Register", new()
        {
            ["FullName"] = "Số điện thoại thiếu",
            ["Email"] = email,
            ["PhoneNumber"] = "09012345",
            ["Address"] = "",
            ["Password"] = "Library@123"
        });
        Assert.Equal(HttpStatusCode.OK, shortPhone.StatusCode);
        await f.WithDbAsync(async db => Assert.False(await db.Users.AnyAsync(row => row.Email == email)));

        var registered = await PostWebFormAsync(browser, "/Account/Register", "/Account/Register", new()
        {
            ["FullName"] = "Bạn đọc xUnit",
            ["Email"] = email,
            ["PhoneNumber"] = "0901234567",
            ["Address"] = "Địa chỉ kiểm thử",
            ["Password"] = "Library@123"
        });
        Assert.Equal(HttpStatusCode.Redirect, registered.StatusCode);

        await f.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(row => row.Email == email);
            var profile = await db.Readers.SingleAsync(row => row.AccountId == user.Id);
            Assert.Equal("PENDING_ACTIVATION", profile.CardStatus);
            Assert.False(string.IsNullOrWhiteSpace(profile.CardCode));
        });

        var duplicate = await PostWebFormAsync(browser, "/Account/Register", "/Account/Register", new()
        {
            ["FullName"] = "Bạn đọc trùng",
            ["Email"] = email,
            ["PhoneNumber"] = "0901234567",
            ["Address"] = "",
            ["Password"] = "Library@123"
        });
        Assert.Equal(HttpStatusCode.OK, duplicate.StatusCode);
        await f.WithDbAsync(async db => Assert.Equal(1, await db.Users.CountAsync(row => row.Email == email)));

        var login = await PostWebFormAsync(browser, "/Account/Login", "/Account/Login", new()
        {
            ["UserName"] = email,
            ["Password"] = "Library@123"
        });
        Assert.Equal(HttpStatusCode.Redirect, login.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await browser.GetAsync("/Account/Profile")).StatusCode);

        var profileUpdate = await PostWebFormAsync(browser, "/Account/Profile", "/Account/UpdateProfile", new()
        {
            ["FullName"] = "Bạn đọc đã sửa",
            ["PhoneNumber"] = "0912345678",
            ["Address"] = "Địa chỉ mới"
        });
        Assert.Equal(HttpStatusCode.Redirect, profileUpdate.StatusCode);
        await f.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(row => row.Email == email);
            Assert.Equal("Bạn đọc đã sửa", user.FullName);
            Assert.Equal("Địa chỉ mới", user.Address);
        });

        var invalidProfileUpdate = await PostWebFormAsync(browser, "/Account/Profile", "/Account/UpdateProfile", new()
        {
            ["FullName"] = "Không được lưu",
            ["PhoneNumber"] = "09012345",
            ["Address"] = "Địa chỉ sai"
        });
        Assert.Equal(HttpStatusCode.Redirect, invalidProfileUpdate.StatusCode);
        await f.WithDbAsync(async db =>
        {
            var user = await db.Users.SingleAsync(row => row.Email == email);
            Assert.Equal("Bạn đọc đã sửa", user.FullName);
            Assert.Equal("0912345678", user.PhoneNumber);
            Assert.Equal("Địa chỉ mới", user.Address);
        });
        var profileNotice = await browser.GetStringAsync("/Account/Profile");
        Assert.Contains("10 chữ số", profileNotice, StringComparison.Ordinal);

        var reader = (await f.Manager.GetFromJsonAsync<Page<UserDto>>($"/api/users?q={Uri.EscapeDataString(email)}"))!.Items.Single();
        var invalidApiUpdate = await f.Librarian.PutAsJsonAsync($"/api/readers/{reader.ProfileId}",
            new MemberUpdateRequest("Không được lưu", "09012345", "Địa chỉ sai", true, false));
        Assert.Equal(HttpStatusCode.BadRequest, invalidApiUpdate.StatusCode);

        var logout = await PostWebFormAsync(browser, "/Account/Profile", "/Account/Logout", new());
        Assert.Equal(HttpStatusCode.Redirect, logout.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/Account/Profile")).StatusCode);

        var staffLogin = await PostWebFormAsync(browser, "/Account/Login", "/Account/Login", new()
        {
            ["UserName"] = "librarian",
            ["Password"] = "Library@123"
        });
        Assert.Equal(HttpStatusCode.OK, staffLogin.StatusCode);
        Assert.Equal(HttpStatusCode.Redirect, (await browser.GetAsync("/Account/Profile")).StatusCode);
    }

    /// <summary>Checks catalog CRUD, public search/detail, and generated copy barcodes.</summary>
    [Fact, Trait("PRD", "3.3.5-3.3.7")]
    public async Task StaffCanMaintainBooksAndCopiesAndReadersCanSearchDetails()
    {
        var title = "QA catalog " + Guid.NewGuid().ToString("N")[..8];
        var metadata = (await f.Manager.GetFromJsonAsync<MetadataDto>("/api/books/metadata"))!;
        var request = NewBookRequest(title, metadata);
        var created = await f.Librarian.PostAsJsonAsync("/api/books", request);
        created.EnsureSuccessStatusCode();
        var result = (await created.Content.ReadFromJsonAsync<OperationResult>())!;
        var bookId = Assert.IsType<int>(result.EntityId);

        var batchResponse = await f.Librarian.PostAsJsonAsync($"/api/books/{bookId}/copies/batch", new AddCopiesRequest(2, "Kệ QA"));
        batchResponse.EnsureSuccessStatusCode();
        var batch = await batchResponse.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(2, batch.GetProperty("count").GetInt32());
        var barcodes = batch.GetProperty("barcodes").EnumerateArray().Select(value => value.GetString()!).ToArray();
        Assert.Equal(2, barcodes.Distinct().Count());

        var copies = (await f.Librarian.GetFromJsonAsync<Page<CopyDto>>($"/api/copies?bookId={bookId}"))!;
        Assert.Equal(2, copies.Total);
        Assert.All(copies.Items, copy => Assert.Equal("AVAILABLE", copy.Status));

        using var guest = f.Factory.CreateClient();
        var results = (await guest.GetFromJsonAsync<PagedResult<BookListVm>>($"/api/books/search?q={Uri.EscapeDataString(title)}"))!;
        var found = Assert.Single(results.Items);
        Assert.Equal(bookId, found.Id);
        Assert.Equal(2, found.Available);
        var detail = await guest.GetFromJsonAsync<BookDetailVm>($"/api/books/{bookId}");
        Assert.Equal(title, detail!.Title);

        request.Title += " updated";
        (await f.Librarian.PutAsJsonAsync($"/api/books/{bookId}", request)).EnsureSuccessStatusCode();
        Assert.Contains((await guest.GetFromJsonAsync<PagedResult<BookListVm>>($"/api/books/search?q={Uri.EscapeDataString(request.Title)}"))!.Items,
            row => row.Id == bookId);

        var firstCopy = copies.Items[0];
        (await f.Librarian.PutAsJsonAsync($"/api/copies/{firstCopy.Id}", new CopyUpdate("Kệ QA-2", "DAMAGED"))).EnsureSuccessStatusCode();
        var changed = (await f.Librarian.GetFromJsonAsync<Page<CopyDto>>($"/api/copies?bookId={bookId}"))!;
        Assert.Contains(changed.Items, copy => copy.Id == firstCopy.Id && copy.Location == "Kệ QA-2" && copy.Status == "DAMAGED");
    }

    /// <summary>Verifies an unpaid new card blocks Web borrowing until the full annual fee is collected.</summary>
    [Fact, Trait("PRD", "3.3.8,3.3.20")]
    public async Task AnnualFeePaymentActivatesTheReaderCardAndEnablesWebRequests()
    {
        var username = "fee_" + Guid.NewGuid().ToString("N")[..10];
        (await f.Manager.PostAsJsonAsync("/api/users", new StaffVm(username, "Độc giả phí", "Library@123", Roles.Reader, true))).EnsureSuccessStatusCode();
        var reader = (await f.Manager.GetFromJsonAsync<Page<UserDto>>($"/api/users?q={username}"))!.Items.Single();
        var profileId = Assert.IsType<Guid>(reader.ProfileId);
        var book = await CreateBookWithCopiesAsync("QA fee " + Guid.NewGuid().ToString("N")[..8], 1);
        using var readerClient = await f.LoginAsync(username);

        var blockedRequest = await readerClient.PostAsJsonAsync("/api/borrow-requests", new BorrowBookRequest(book.Book.Id));
        Assert.Equal(HttpStatusCode.BadRequest, blockedRequest.StatusCode);

        var createFee = await f.Librarian.PostAsJsonAsync($"/api/readers/{profileId}/card", new CreateAnnualFeeRequest(1));
        createFee.EnsureSuccessStatusCode();
        var feeData = await createFee.Content.ReadFromJsonAsync<JsonElement>();
        var feeId = feeData.GetProperty("feeId").GetInt32();
        var amount = feeData.GetProperty("amount").GetDecimal();
        var unpaid = (await readerClient.GetFromJsonAsync<List<ReaderFeeVm>>("/api/fees/mine"))!;
        Assert.Contains(unpaid, fee => fee.Id == feeId && !fee.Paid && fee.Amount == amount);

        var partial = await f.Librarian.PostAsJsonAsync($"/api/fees/{feeId}/pay", new PayFeeDto(amount - 1, DateTime.UtcNow));
        Assert.Equal(HttpStatusCode.BadRequest, partial.StatusCode);
        (await f.Librarian.PostAsJsonAsync($"/api/fees/{feeId}/pay", new PayFeeDto(amount, DateTime.UtcNow))).EnsureSuccessStatusCode();

        var paid = (await readerClient.GetFromJsonAsync<List<ReaderFeeVm>>("/api/fees/mine"))!;
        Assert.Contains(paid, fee => fee.Id == feeId && fee.Paid);
        await f.WithDbAsync(async db =>
        {
            var profile = await db.Readers.SingleAsync(row => row.Id == profileId);
            Assert.Equal("ACTIVE", profile.CardStatus);
            Assert.NotNull(profile.CardExpiry);
        });

        var allowedRequest = await readerClient.PostAsJsonAsync("/api/borrow-requests", new BorrowBookRequest(book.Book.Id));
        allowedRequest.EnsureSuccessStatusCode();
        var requestId = (await allowedRequest.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("entityId").GetInt32();
        (await readerClient.PostAsync($"/api/borrow-requests/{requestId}/cancel", null)).EnsureSuccessStatusCode();
    }

    /// <summary>Exercises Web borrow requests, both renewal paths, return fines, payment, reviews, and history.</summary>
    [Fact, Trait("PRD", "3.3.10-3.3.11,3.3.13-3.3.15,3.3.17,3.3.19")]
    public async Task CirculationRequestRenewalReturnFineReviewAndHistoryWorkTogether()
    {
        var (reader, codes) = await f.ScenarioAsync(2);
        var copy = (await f.Librarian.GetFromJsonAsync<Page<CopyDto>>($"/api/copies?q={codes[0]}"))!.Items.Single();
        using var readerApi = await f.LoginAsync(reader.UserName);
        using var readerWeb = f.Factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });
        var webLogin = await PostWebFormAsync(readerWeb, "/Account/Login", "/Account/Login", new()
        {
            ["UserName"] = reader.UserName,
            ["Password"] = "Library@123"
        });
        Assert.Equal(HttpStatusCode.Redirect, webLogin.StatusCode);

        var detailsPage = await readerWeb.GetAsync($"/Catalog/Details/{copy.BookId}");
        Assert.Equal(HttpStatusCode.OK, detailsPage.StatusCode);
        var ineligibleReview = await readerApi.PostAsJsonAsync($"/api/books/{copy.BookId}/reviews", new ReviewRequest(4, "Chưa mượn"));
        Assert.Equal(HttpStatusCode.BadRequest, ineligibleReview.StatusCode);

        var webRequest = await readerApi.PostAsJsonAsync("/api/borrow-requests", new BorrowBookRequest(copy.BookId));
        webRequest.EnsureSuccessStatusCode();
        var requestId = (await webRequest.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("entityId").GetInt32();
        var queued = (await f.Librarian.GetFromJsonAsync<List<WebBorrowRequestDto>>("/api/borrow-requests"))!;
        Assert.Contains(queued, row => row.Id == requestId && row.Status == "PENDING");
        var confirmation = await f.Librarian.PostAsync($"/api/borrow-requests/{requestId}/confirm", null);
        confirmation.EnsureSuccessStatusCode();

        var active = (await readerApi.GetFromJsonAsync<Page<LoanDto>>("/api/loans/mine?active=true"))!;
        var firstItem = active.Items.Single();
        Assert.Equal("ON_LOAN", firstItem.Status);
        var readerRenewal = await readerApi.PostAsync($"/api/loans/{firstItem.Id}/renew", null);
        readerRenewal.EnsureSuccessStatusCode();
        Assert.Equal(HttpStatusCode.BadRequest, (await readerApi.PostAsync($"/api/loans/{firstItem.Id}/renew", null)).StatusCode);

        var deskLoan = await f.Librarian.PostAsJsonAsync("/api/loans", new BorrowRequest(reader.Id, [codes[1]], Guid.NewGuid()));
        deskLoan.EnsureSuccessStatusCode();
        var deskItems = (await readerApi.GetFromJsonAsync<Page<LoanDto>>("/api/loans/mine?active=true"))!.Items;
        var secondItem = deskItems.Single(item => item.CopyCode == codes[1]);
        (await f.Librarian.PostAsJsonAsync($"/api/loans/{secondItem.Id}/renew-for-reader", new RenewForReaderRequest(reader.Id))).EnsureSuccessStatusCode();

        (await readerApi.PostAsJsonAsync($"/api/books/{copy.BookId}/reviews", new ReviewRequest(5, "Đánh giá lần đầu"))).EnsureSuccessStatusCode();
        (await readerApi.PostAsJsonAsync($"/api/books/{copy.BookId}/reviews", new ReviewRequest(3, "Đánh giá đã cập nhật"))).EnsureSuccessStatusCode();
        var reviews = (await f.Factory.CreateClient().GetFromJsonAsync<List<ReviewDto>>($"/api/books/{copy.BookId}/reviews"))!;
        var review = Assert.Single(reviews);
        Assert.Equal(3, review.Stars);

        var damagedReturn = await f.Librarian.PostAsJsonAsync("/api/loans/return", new ReturnRequest(firstItem.CopyCode) { Condition = "DAMAGED" });
        Assert.True(damagedReturn.IsSuccessStatusCode, await damagedReturn.Content.ReadAsStringAsync());
        (await f.Librarian.PostAsJsonAsync("/api/loans/return", new ReturnRequest(codes[1]))).EnsureSuccessStatusCode();
        var fines = (await readerApi.GetFromJsonAsync<List<FineDto>>("/api/fines/mine"))!;
        var fine = Assert.Single(fines);
        Assert.Equal("DAMAGE", fine.Type);
        Assert.False(fine.Paid);
        (await f.Librarian.PostAsJsonAsync($"/api/fines/{fine.Id}/pay", new PayFeeDto(fine.Amount, DateTime.UtcNow))).EnsureSuccessStatusCode();
        Assert.True((await readerApi.GetFromJsonAsync<List<FineDto>>("/api/fines/mine"))!.Single().Paid);

        var history = (await readerApi.GetFromJsonAsync<Page<LoanDto>>("/api/loans/mine"))!;
        Assert.Equal(2, history.Total);
        Assert.All(history.Items, item => Assert.Equal("RETURNED", item.Status));
        Assert.Contains(firstItem.CopyCode, await readerWeb.GetStringAsync("/MyLoans"));
    }

    /// <summary>Exercises the reservation queue from unavailable-book rejection through pickup and cancellation.</summary>
    [Fact, Trait("PRD", "3.3.12,3.3.16")]
    public async Task ReservationWaitsForReturnThenStaffHoldsAndConfirmsPickup()
    {
        var (borrower, _) = await f.ScenarioAsync(1);
        var (waiter, _) = await f.ScenarioAsync(1);
        var (book, codes) = await CreateBookWithCopiesAsync("QA reserve " + Guid.NewGuid().ToString("N")[..8], 1);
        using var waiterClient = await f.LoginAsync(waiter.UserName);

        Assert.Equal(HttpStatusCode.BadRequest,
            (await waiterClient.PostAsJsonAsync("/api/reservations", new ReserveBookRequest(book.Id))).StatusCode);
        (await f.Librarian.PostAsJsonAsync("/api/loans", new BorrowRequest(borrower.Id, codes, Guid.NewGuid()))).EnsureSuccessStatusCode();

        var firstRequest = await waiterClient.PostAsJsonAsync("/api/reservations", new ReserveBookRequest(book.Id));
        firstRequest.EnsureSuccessStatusCode();
        var firstId = (await firstRequest.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("entityId").GetInt32();
        (await waiterClient.PostAsync($"/api/reservations/{firstId}/cancel", null)).EnsureSuccessStatusCode();

        var request = await waiterClient.PostAsJsonAsync("/api/reservations", new ReserveBookRequest(book.Id));
        request.EnsureSuccessStatusCode();
        var reservationId = (await request.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("entityId").GetInt32();
        Assert.Equal(HttpStatusCode.BadRequest, (await f.Librarian.PostAsync($"/api/reservations/{reservationId}/hold", null)).StatusCode);

        (await f.Librarian.PostAsJsonAsync("/api/loans/return", new ReturnRequest(codes[0]))).EnsureSuccessStatusCode();
        var waiting = (await waiterClient.GetFromJsonAsync<List<ReservationDto>>("/api/reservations/mine"))!
            .Single(row => row.Id == reservationId);
        Assert.Equal("WAITING", waiting.Status);

        // The PRD assigns copy-holding to the staff reservation-management flow.
        (await f.Librarian.PostAsync($"/api/reservations/{reservationId}/hold", null)).EnsureSuccessStatusCode();
        var ready = (await waiterClient.GetFromJsonAsync<List<ReservationDto>>("/api/reservations/mine"))!
            .Single(row => row.Id == reservationId);
        Assert.Equal("READY", ready.Status);
        Assert.Equal(codes[0], ready.CopyCode);

        var pickup = await f.Librarian.PostAsync($"/api/reservations/{reservationId}/confirm", null);
        pickup.EnsureSuccessStatusCode();
        var fulfilled = (await waiterClient.GetFromJsonAsync<List<ReservationDto>>("/api/reservations/mine"))!
            .Single(row => row.Id == reservationId);
        Assert.Equal("FULFILLED", fulfilled.Status);
        Assert.Single((await waiterClient.GetFromJsonAsync<Page<LoanDto>>("/api/loans/mine?active=true"))!.Items);
    }

    /// <summary>Checks report data and both downloadable formats, including invalid date-range handling.</summary>
    [Fact, Trait("PRD", "3.3.18")]
    public async Task StaffCanBuildStatisticsAndExportCsvAndExcel()
    {
        var statsResponse = await f.Librarian.GetAsync("/api/reports/statistics?from=2020-01-01&to=2030-01-01");
        statsResponse.EnsureSuccessStatusCode();
        var stats = (await statsResponse.Content.ReadFromJsonAsync<StatisticsVm>())!;
        Assert.NotNull(stats.Dashboard);
        Assert.NotNull(stats.Monthly);
        Assert.NotNull(stats.TopBooks);
        Assert.NotNull(stats.TopReaders);
        Assert.NotNull(stats.Overdue);

        var csv = await f.Librarian.GetAsync("/api/reports/export.csv");
        csv.EnsureSuccessStatusCode();
        var csvText = Encoding.UTF8.GetString(await csv.Content.ReadAsByteArrayAsync()).TrimStart('\uFEFF');
        Assert.StartsWith("Loai,ChiTiet,SoLuong", csvText);

        var excel = await f.Librarian.GetAsync("/api/reports/export.xlsx");
        excel.EnsureSuccessStatusCode();
        var workbook = await excel.Content.ReadAsByteArrayAsync();
        Assert.True(workbook.Length > 4);
        Assert.Equal("PK", Encoding.ASCII.GetString(workbook, 0, 2));

        Assert.Equal(HttpStatusCode.BadRequest,
            (await f.Librarian.GetAsync("/api/reports/statistics?from=2030-01-01&to=2020-01-01")).StatusCode);
    }

    /// <summary>Checks Manager-only staff creation and password reset while rejecting the same operation for Librarians.</summary>
    [Fact, Trait("PRD", "3.3.4")]
    public async Task ManagerCanCreateAndResetStaffButLibrarianCannot()
    {
        var username = "staff_" + Guid.NewGuid().ToString("N")[..10];
        (await f.Manager.PostAsJsonAsync("/api/users", new StaffVm(username, "Thủ thư test", "OldPass@123", Roles.Librarian, true))).EnsureSuccessStatusCode();
        var staff = (await f.Manager.GetFromJsonAsync<Page<UserDto>>($"/api/users?q={username}&role=Librarian"))!.Items.Single();
        var resetPath = $"/api/users/{staff.Id}/password";
        Assert.Equal(HttpStatusCode.Forbidden,
            (await f.Librarian.PostAsJsonAsync(resetPath, new ResetPasswordRequest("NewPass@123"))).StatusCode);
        (await f.Manager.PostAsJsonAsync(resetPath, new ResetPasswordRequest("NewPass@123"))).EnsureSuccessStatusCode();

        using var oldPassword = f.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await oldPassword.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "OldPass@123"))).StatusCode);
        using var newPassword = f.Factory.CreateClient();
        Assert.Equal(HttpStatusCode.OK,
            (await newPassword.PostAsJsonAsync("/api/auth/login", new LoginRequest(username, "NewPass@123"))).StatusCode);
    }

    /// <summary>Creates an isolated active catalog entry with a requested number of server-generated copies.</summary>
    private async Task<(BookDto Book, string[] Codes)> CreateBookWithCopiesAsync(string title, int count)
    {
        var metadata = (await f.Manager.GetFromJsonAsync<MetadataDto>("/api/books/metadata"))!;
        var request = NewBookRequest(title, metadata);
        var create = await f.Librarian.PostAsJsonAsync("/api/books", request);
        create.EnsureSuccessStatusCode();
        var result = (await create.Content.ReadFromJsonAsync<OperationResult>())!;
        var id = Assert.IsType<int>(result.EntityId);
        var batch = await f.Librarian.PostAsJsonAsync($"/api/books/{id}/copies/batch", new AddCopiesRequest(count, "Kệ xUnit"));
        batch.EnsureSuccessStatusCode();
        var data = await batch.Content.ReadFromJsonAsync<JsonElement>();
        var codes = data.GetProperty("barcodes").EnumerateArray().Select(value => value.GetString()!).ToArray();
        var book = (await f.Manager.GetFromJsonAsync<BookDto>($"/api/books/{id}"))!;
        return (book, codes);
    }

    /// <summary>Builds a valid new-book request from seeded metadata and a unique numeric ISBN.</summary>
    private static BookRequest NewBookRequest(string title, MetadataDto metadata)
        => new()
        {
            Title = title,
            Isbn = "978" + DateTime.UtcNow.Ticks.ToString()[^10..],
            Year = DateTime.UtcNow.Year,
            CategoryId = metadata.Categories[0].Id,
            PublisherId = metadata.Publishers[0].Id,
            AuthorIds = [metadata.Authors[0].Id]
        };

    /// <summary>Posts a Web form with a fresh anti-forgery token from its GET page.</summary>
    private static async Task<HttpResponseMessage> PostWebFormAsync(HttpClient client, string tokenPage, string target,
        Dictionary<string, string> values)
    {
        var html = await client.GetStringAsync(tokenPage);
        var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"").Groups[1].Value;
        Assert.False(string.IsNullOrWhiteSpace(token), $"No anti-forgery token found on {tokenPage}.");
        values["__RequestVerificationToken"] = token;
        return await client.PostAsync(target, new FormUrlEncodedContent(values));
    }
}
