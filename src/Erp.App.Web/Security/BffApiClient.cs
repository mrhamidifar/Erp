using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Erp.Contracts.Security;

namespace Erp.App.Web.Security;

public sealed record ApiResult(bool Success, int StatusCode, string? ErrorCode, string? ErrorMessage)
{
    public static ApiResult Ok(int status = StatusCodes.Status200OK) => new(true, status, null, null);
}

public sealed record ApiResult<T>(bool Success, int StatusCode, T? Value, string? ErrorCode, string? ErrorMessage);

/// <summary>
/// The BFF's only door to Erp.Api. Every call carries the access token taken from the
/// server-side session; the browser never receives a JWT. A 401 triggers exactly one refresh.
/// </summary>
public sealed class BffApiClient(
    IHttpClientFactory httpClientFactory,
    IBffSessionStore store,
    BffSessionContext context,
    IConfiguration? configuration = null)
{
    private HttpClient Client => httpClientFactory.CreateClient(BffHttpClients.Api);

    private string SessionId => context.SessionId ?? throw new BffSessionExpiredException();

    public async Task<MeResponse?> GetMeAsync(CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(HttpMethod.Get, "/api/me", null, cancellationToken);
        if (response.StatusCode is HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
        {
            return null;
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<MeResponse>(cancellationToken);
    }

    public async Task<ApiResult> ChangePasswordAsync(ChangePasswordRequest request, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(HttpMethod.Post, "/api/auth/change-password", request, cancellationToken);
        return response.IsSuccessStatusCode
            ? ApiResult.Ok((int)response.StatusCode)
            : await ToErrorAsync(response, cancellationToken);
    }

    public async Task LogoutAsync(CancellationToken cancellationToken = default)
    {
        var session = await store.GetAsync(SessionId, cancellationToken);
        if (session is null)
        {
            return;
        }

        using var response = await SendWithTokenAsync(HttpMethod.Post, "/api/auth/logout", new LogoutRequest(session.RefreshToken), cancellationToken);
    }

    public async Task LogoutAllAsync(CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(HttpMethod.Post, "/api/auth/logout-all", null, cancellationToken);
    }

    public async Task<ApiResult<T>> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(HttpMethod.Get, path, null, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    public async Task<ApiResult<T>> SendAsync<T>(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(method, path, body, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    public async Task<ApiResult> SendAsync(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(method, path, body, cancellationToken);
        return response.IsSuccessStatusCode
            ? ApiResult.Ok((int)response.StatusCode)
            : await ToErrorAsync(response, cancellationToken);
    }

    /// <summary>Sessions list needs the current refresh token to mark "this device".</summary>
    public async Task<ApiResult<T>> GetWithRefreshTokenAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        var session = await store.GetAsync(SessionId, cancellationToken) ?? throw new BffSessionExpiredException();
        using var request = new HttpRequestMessage(HttpMethod.Get, path);
        request.Headers.TryAddWithoutValidation("X-Refresh-Token", session.RefreshToken);
        using var response = await SendCoreAsync(request, cancellationToken);
        return await ReadAsync<T>(response, cancellationToken);
    }

    public async Task<string> GetTextAsync(string path, CancellationToken cancellationToken = default)
    {
        using var response = await SendWithTokenAsync(HttpMethod.Get, path, null, cancellationToken);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsStringAsync(cancellationToken);
    }

    private async Task<HttpResponseMessage> SendWithTokenAsync(HttpMethod method, string path, object? body, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, path);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await SendCoreAsync(request, cancellationToken);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        if (configuration?.GetValue("Security:Enabled", true) == false)
            return await httpClientFactory.CreateClient(BffHttpClients.Direct).SendAsync(request, cancellationToken);

        request.Options.Set(BffTokenHandler.SessionKey, SessionId);
        return await Client.SendAsync(request, cancellationToken);
    }

    private static async Task<ApiResult<T>> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var value = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            return new ApiResult<T>(true, (int)response.StatusCode, value, null, null);
        }

        var error = await ToErrorAsync(response, cancellationToken);
        return new ApiResult<T>(false, error.StatusCode, default, error.ErrorCode, error.ErrorMessage);
    }

    private static async Task<ApiResult> ToErrorAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        string? code = null;
        string? message = null;
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (json.RootElement.TryGetProperty("code", out var codeElement))
            {
                code = codeElement.GetString();
            }

            if (json.RootElement.TryGetProperty("message", out var messageElement))
            {
                message = messageElement.GetString();
            }
        }
        catch (JsonException)
        {
        }

        return new ApiResult(false, (int)response.StatusCode, code, message);
    }
}
