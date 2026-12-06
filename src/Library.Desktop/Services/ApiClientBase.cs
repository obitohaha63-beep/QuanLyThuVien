using Microsoft.Extensions.Options;
using System.Text.Json;

namespace Library.Desktop.Services;

/// <summary>Shared server settings and authenticated HTTP session for typed desktop API clients.</summary>
public abstract class ApiClientBase
{
    /// <summary>Creates a typed client over the authenticated desktop session.</summary>
    protected ApiClientBase(LibraryApiClient api)
    {
        Api = api;
        ApiSettings = Options.Create(api.Settings);
    }

    /// <summary>Shared session that owns the access token and checks HTTP errors.</summary>
    protected LibraryApiClient Api { get; }

    /// <summary>Configured HTTP pipeline used by all typed clients in the session.</summary>
    protected HttpClient HttpClient => Api.HttpClient;

    /// <summary>Base URL and API configuration supplied through the Options pattern.</summary>
    protected IOptions<ApiSettings> ApiSettings { get; }

    /// <summary>Reads a JSON response value returned by the shared HTTP session.</summary>
    internal static T ReadResult<T>(JsonElement? result, string message = "Máy chủ không trả về kết quả thao tác.")
        => result.HasValue
            ? JsonSerializer.Deserialize<T>(result.Value.GetRawText(), new JsonSerializerOptions(JsonSerializerDefaults.Web))!
            : throw new InvalidOperationException(message);
}

/// <summary>Settings that can be replaced with appsettings in a later deployment.</summary>
public sealed class ApiSettings
{
    /// <summary>Base address entered on the login screen.</summary>
    public string BaseUrl { get; set; } = "http://localhost:5080/";
}
