using System.Net.Http.Headers;

namespace Library.Desktop.Services;

/// <summary>Adds the current desktop JWT to outgoing API requests.</summary>
public sealed class JwtBearerTokenHandler(Func<string?> getToken) : DelegatingHandler(new HttpClientHandler())
{
    /// <summary>Adds a bearer header when the authenticated session has an access token.</summary>
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var token = getToken();
        if (!string.IsNullOrWhiteSpace(token) && request.Headers.Authorization is null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return base.SendAsync(request, cancellationToken);
    }
}
