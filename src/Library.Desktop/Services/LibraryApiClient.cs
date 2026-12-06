using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Library.Core;
namespace Library.Desktop.Services;
public class LibraryApiClient : IDisposable
{
    private HttpClient http = new();
    private readonly bool ownsHttp = true;
    private string? accessToken;
    public UserDto? CurrentUser { get; private set; }
    public string? AccessToken => accessToken;
    public HttpClient HttpClient => http;
    public ApiSettings Settings { get; } = new();

    /// <summary>Creates an API client that manages its own HTTP connection.</summary>
    public LibraryApiClient() { }

    /// <summary>Creates a client around a supplied HTTP pipeline so integration tests can use TestServer.</summary>
    public LibraryApiClient(HttpClient http)
    {
        this.http = http;
        ownsHttp = false;
    }

    public void SetBaseUrl(string url)
    {
        // A supplied client owns its handler and address; keep it for the whole test session.
        if (!ownsHttp) return;
        var address = new Uri(url.TrimEnd('/') + "/");
        if (http.BaseAddress == address) return;
        // A new server starts a new session; HttpClient.BaseAddress cannot change after a request.
        http.Dispose();
        Settings.BaseUrl = address.ToString();
        http = new HttpClient(new JwtBearerTokenHandler(() => accessToken)) { BaseAddress = address };
        accessToken = null;
        CurrentUser = null;
    }
    public async Task LoginAsync(string user, string password)
    {
        var response = await http.PostAsJsonAsync("api/auth/login", new LoginRequest(user, password)); await EnsureAsync(response);
        var json = await response.Content.ReadFromJsonAsync<JsonElement>();
        accessToken = json.GetProperty("accessToken").GetString();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        CurrentUser = await GetAsync<UserDto>("api/auth/me");
        if (CurrentUser.Role == Roles.Reader) { http.DefaultRequestHeaders.Authorization = null; throw new InvalidOperationException("Bạn đọc vui lòng sử dụng Website."); }
    }
    public async Task<T> GetAsync<T>(string path) { using var r = await http.GetAsync(path); await EnsureAsync(r); return (await r.Content.ReadFromJsonAsync<T>())!; }
    public async Task<JsonElement?> SaveAsync(string path, object data, bool update = false)
    {
        InputValidation.EnsureValid(data);
        using var r = update ? await http.PutAsJsonAsync(path, data) : await http.PostAsJsonAsync(path, data); await EnsureAsync(r);
        var body = await r.Content.ReadAsStringAsync(); return string.IsNullOrWhiteSpace(body) ? null : JsonSerializer.Deserialize<JsonElement>(body);
    }

    /// <summary>Adds several physical copies and lets the server generate each barcode.</summary>
    public Task<JsonElement?> AddCopiesAsync(int bookId, int quantity, string shelf)
        => SaveAsync($"api/books/{bookId}/copies/batch", new AddCopiesRequest(quantity, shelf));

    /// <summary>Updates contact and card state through the GUID-based reader endpoint.</summary>
    public Task<JsonElement?> UpdateReaderAsync(Guid readerProfileId, MemberUpdateRequest request)
        => SaveAsync($"api/readers/{readerProfileId}", request, update: true);

    public async Task DeleteAsync(string path)
    {
        using var response = await http.DeleteAsync(path);
        await EnsureAsync(response);
    }

    /// <summary>Sends a POST request for actions that do not need a separate typed response.</summary>
    public async Task PostAsync(string path, object? data = null)
    {
        using var response = data == null ? await http.PostAsync(path, content: null) : await http.PostAsJsonAsync(path, data);
        await EnsureAsync(response);
    }

    /// <summary>Downloads a report file after checking that the server returned a successful response.</summary>
    public async Task<byte[]> DownloadAsync(string path)
    {
        using var response = await http.GetAsync(path);
        await EnsureAsync(response);
        return await response.Content.ReadAsByteArrayAsync();
    }

    public async Task<string> UploadBookImageAsync(string filePath)
    {
        using var form = new MultipartFormDataContent();
        await using var stream = File.OpenRead(filePath);
        using var content = new StreamContent(stream);
        content.Headers.ContentType = new MediaTypeHeaderValue(Path.GetExtension(filePath).ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => "image/jpeg", ".png" => "image/png", ".gif" => "image/gif", _ => "image/webp"
        });
        form.Add(content, "file", Path.GetFileName(filePath));
        using var response = await http.PostAsync("api/book-images", form);
        await EnsureAsync(response);
        var result = await response.Content.ReadFromJsonAsync<JsonElement>();
        return result.GetProperty("imagePath").GetString()!;
    }

    /// <summary>Clears local identity details and the bearer header when the user signs out.</summary>
    public void Logout()
    {
        accessToken = null;
        http.DefaultRequestHeaders.Authorization = null;
        CurrentUser = null;
    }
    private static async Task EnsureAsync(HttpResponseMessage r)
    {
        if (r.IsSuccessStatusCode) return;
        if ((int)r.StatusCode == 401) throw new InvalidOperationException("Phiên không hợp lệ, tài khoản bị khóa hoặc thông tin đăng nhập sai. Vui lòng đăng nhập lại.");
        if ((int)r.StatusCode == 403) throw new InvalidOperationException("Bạn không có quyền thực hiện chức năng này.");
        try { var e = await r.Content.ReadFromJsonAsync<JsonElement>(); if (e.TryGetProperty("message", out var m)) throw new InvalidOperationException(m.GetString());
            if (e.TryGetProperty("errors", out var errors)) throw new InvalidOperationException(string.Join("\n", errors.EnumerateObject().SelectMany(p => p.Value.EnumerateArray().Select(v => v.GetString())))); }
        catch (JsonException) { }
        throw new InvalidOperationException("Không thể hoàn tất yêu cầu. Vui lòng tải lại dữ liệu.");
    }
    public void Dispose()
    {
        if (ownsHttp) http.Dispose();
    }
}
