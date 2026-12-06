using Library.Server.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using System.Net.Http.Json;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Library.Core;
namespace Library.Tests;
public class FailureSwitch : SaveChangesInterceptor
{
    public int FailOnNextSave;
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        if (Interlocked.Exchange(ref FailOnNextSave, 0) == 1)
            throw new InvalidOperationException("Simulated failure before the database write.");
        return ValueTask.FromResult(result);
    }
}
public class TestFactory(string connection, FailureSwitch failure) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureServices(s => { s.RemoveAll<LibraryDbContext>(); s.RemoveAll<DbContextOptions<LibraryDbContext>>(); s.AddDbContext<LibraryDbContext>(o => o.UseSqlServer(connection).AddInterceptors(failure)); });
    }
}
public class SqlFixture : IAsyncLifetime
{
    public readonly string DatabaseName = "LibraryPoc_Test_" + Guid.NewGuid().ToString("N");
    public readonly FailureSwitch Failure = new();
    public TestFactory Factory { get; private set; } = null!;
    public HttpClient Manager { get; private set; } = null!;
    public HttpClient Librarian { get; private set; } = null!;
    public async Task InitializeAsync()
    {
        var server = Environment.GetEnvironmentVariable("LIBRARY_TEST_SERVER") ?? ".\\SQLEXPRESS";
        Factory = new($"Server={server};Database={DatabaseName};Trusted_Connection=True;TrustServerCertificate=True", Failure);
        using var scope = Factory.Services.CreateScope(); await SeedData.InitializeAsync(scope.ServiceProvider);
        Manager = await LoginAsync("manager"); Librarian = await LoginAsync("librarian");
    }
    public async Task<HttpClient> LoginAsync(string name)
    {
        var client = Factory.CreateClient(new() { AllowAutoRedirect = false });
        var response = await client.PostAsJsonAsync("/api/auth/login", new LoginRequest(name, "Library@123"));
        if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
        {
            var failure = await response.Content.ReadFromJsonAsync<JsonElement>();
            if (!failure.TryGetProperty("errorCode", out var errorCode)
                || errorCode.GetString() != "DESKTOP_READER_FORBIDDEN")
            {
                response.EnsureSuccessStatusCode();
            }

            // Reader accounts use the Web cookie flow; keep staff accounts on the Desktop bearer flow.
            var html = await client.GetStringAsync("/Account/Login");
            var token = Regex.Match(html, "name=\"__RequestVerificationToken\"[^>]*value=\"([^\"]+)\"")
                .Groups[1].Value;
            if (string.IsNullOrWhiteSpace(token))
                throw new InvalidOperationException("Web login form did not provide an anti-forgery token.");
            var webLogin = await client.PostAsync("/Account/Login", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["UserName"] = name,
                ["Password"] = "Library@123",
                ["__RequestVerificationToken"] = token
            }));
            if (webLogin.StatusCode != System.Net.HttpStatusCode.Redirect)
                throw new InvalidOperationException("Reader Web login failed: " + await webLogin.Content.ReadAsStringAsync());
            return client;
        }

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("accessToken").GetString());
        return client;
    }
    public async Task<(UserDto Reader, string[] Codes)> ScenarioAsync(int copies = 4)
    {
        var unique = Guid.NewGuid().ToString("N")[..10]; var username = "test_" + unique;
        var r = await Manager.PostAsJsonAsync("/api/users", new StaffVm(username, "Bạn đọc thử " + unique, "Library@123", Roles.Reader, true)); r.EnsureSuccessStatusCode();
        var users = (await Manager.GetFromJsonAsync<Page<UserDto>>("/api/users?q=" + username))!; var reader = users.Items.Single();
        if (reader.ProfileId is not Guid readerProfileId) throw new InvalidOperationException("Test reader profile was not created.");
        var cardResponse = await Librarian.PostAsJsonAsync($"/api/readers/{readerProfileId}/card", new CreateAnnualFeeRequest(1));
        cardResponse.EnsureSuccessStatusCode();
        var fee = await cardResponse.Content.ReadFromJsonAsync<JsonElement>();
        var feeId = fee.GetProperty("feeId").GetInt32();
        var feeAmount = fee.GetProperty("amount").GetDecimal();
        (await Librarian.PostAsJsonAsync($"/api/fees/{feeId}/pay", new PayFeeDto(feeAmount, DateTime.UtcNow))).EnsureSuccessStatusCode();
        var codes = Enumerable.Range(1, copies).Select(i => $"T{unique}_{i}".ToUpperInvariant()).ToArray();
        var book = (await Manager.GetFromJsonAsync<Page<BookDto>>("/api/books"))!.Items.First();
        foreach (var code in codes) (await Manager.PostAsJsonAsync("/api/copies", new CopyRequest(book.Id, code, "Kệ test"))).EnsureSuccessStatusCode();
        return (reader, codes);
    }
    public async Task WithDbAsync(Func<LibraryDbContext, Task> action) { using var scope = Factory.Services.CreateScope(); await action(scope.ServiceProvider.GetRequiredService<LibraryDbContext>()); }
    public async Task DisposeAsync()
    {
        // Only the unique, task-owned test database is removed; never the demo database.
        if (!DatabaseName.StartsWith("LibraryPoc_Test_", StringComparison.Ordinal)) throw new InvalidOperationException("Unsafe test database name.");
        try
        {
            if (Factory is not null)
                await WithDbAsync(db => db.Database.EnsureDeletedAsync());
        }
        finally
        {
            Manager?.Dispose();
            Librarian?.Dispose();
            if (Factory is not null) await Factory.DisposeAsync();
        }
    }
}
[CollectionDefinition("SQL Server", DisableParallelization = true)] public class SqlCollection : ICollectionFixture<SqlFixture> { }
