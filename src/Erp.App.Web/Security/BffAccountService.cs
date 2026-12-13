using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text.Json;
using Erp.Contracts.Security;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Erp.App.Web.Security;

public sealed record BffLoginOutcome(bool Success, string? Error, DateTimeOffset? LockedUntil, bool MustChangePassword = false)
{
    public static BffLoginOutcome Fail(string error) => new(false, error, null);
}

/// <summary>
/// Owns the BFF sign-in/sign-out flow. Tokens are written to <see cref="IBffSessionStore"/>
/// and the browser receives only a Data-Protection-protected cookie containing the session id.
/// </summary>
public sealed class BffAccountService(
    IHttpClientFactory httpClientFactory,
    IBffSessionStore store,
    ILogger<BffAccountService> logger)
{
    public const string DisplayNameClaim = "display_name";
    public const string PasswordChangeClaim = "pwd_change";

    private HttpClient Direct => httpClientFactory.CreateClient(BffHttpClients.Direct);

    public async Task<BffLoginOutcome> SignInAsync(
        HttpContext http,
        string userName,
        string password,
        string? returnUrl,
        CancellationToken cancellationToken)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/login")
        {
            Content = JsonContent.Create(new LoginRequest(userName, password, DeviceName(http.Request.Headers.UserAgent.ToString())))
        };
        request.Headers.TryAddWithoutValidation("X-Device-Name", DeviceName(http.Request.Headers.UserAgent.ToString()));
        using var response = await Direct.SendAsync(request, cancellationToken);

        if (response.StatusCode == HttpStatusCode.Locked)
        {
            var until = await ReadLockedUntilAsync(response, cancellationToken);
            return new BffLoginOutcome(false, "locked", until);
        }

        if (!response.IsSuccessStatusCode)
        {
            // Deliberately identical for unknown user, wrong password and inactive account.
            return BffLoginOutcome.Fail("invalid");
        }

        var login = await response.Content.ReadFromJsonAsync<LoginResponse>(cancellationToken);
        if (login is null)
        {
            return BffLoginOutcome.Fail("invalid");
        }

        var me = await GetMeAsync(login.AccessToken, cancellationToken);
        if (me is null) return BffLoginOutcome.Fail("server");
        var idle = me.IdleTimeoutMinutes;
        var session = new BffSession(
            BffSessionId.New(),
            me.Id,
            me.UserName,
            me.DisplayName,
            me.Roles,
            login.AccessToken,
            login.RefreshToken,
            login.ExpiresAt,
            login.MustChangePassword,
            idle);
        await store.CreateAsync(session, idle, cancellationToken);

        // The ticket contains only the opaque server-side session identifier. User data,
        // roles and tokens remain in the session cache and are loaded from /api/me.
        var claims = new List<Claim> { new(BffTokenProvider.SessionIdClaim, session.SessionId) };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await http.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties { IsPersistent = false, AllowRefresh = true });

        logger.LogInformation("BFF sign-in succeeded.");
        return new BffLoginOutcome(true, null, null, login.MustChangePassword);
    }

    public async Task SignOutAsync(HttpContext http, bool revokeRefreshToken, CancellationToken cancellationToken)
    {
        var sessionId = http.User.FindFirst(BffTokenProvider.SessionIdClaim)?.Value;
        if (sessionId is not null)
        {
            var session = await store.GetAsync(sessionId, cancellationToken);
            if (session is not null && revokeRefreshToken)
            {
                try
                {
                    using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/logout")
                    {
                        Content = JsonContent.Create(new LogoutRequest(session.RefreshToken))
                    };
                    request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", session.AccessToken);
                    using var response = await Direct.SendAsync(request, cancellationToken);
                }
                catch (HttpRequestException ex)
                {
                    logger.LogWarning(ex, "API logout failed; the local session is still removed.");
                }
            }

            await store.RemoveAsync(sessionId, cancellationToken);
        }

        await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
    }

    public async Task<ApiResult> ChangePasswordAsync(HttpContext http, string currentPassword, string newPassword, CancellationToken cancellationToken)
    {
        var sessionId = http.User.FindFirst(BffTokenProvider.SessionIdClaim)?.Value;
        if (sessionId is null)
        {
            return new ApiResult(false, StatusCodes.Status401Unauthorized, "unauthenticated", null);
        }

        var session = await store.GetAsync(sessionId, cancellationToken);
        if (session is null)
        {
            return new ApiResult(false, StatusCodes.Status401Unauthorized, "unauthenticated", null);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/auth/change-password")
        {
            Content = JsonContent.Create(new ChangePasswordRequest(currentPassword, newPassword))
        };
        request.Options.Set(BffTokenHandler.SessionKey, sessionId);
        using var response = await httpClientFactory.CreateClient(BffHttpClients.Api).SendAsync(request, cancellationToken);
        if (response.IsSuccessStatusCode)
        {
            return ApiResult.Ok((int)response.StatusCode);
        }

        var code = await ReadErrorCodeAsync(response, cancellationToken);
        return new ApiResult(false, (int)response.StatusCode, code, null);
    }

    private async Task<MeResponse?> GetMeAsync(string accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/api/me");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        using var response = await Direct.SendAsync(request, cancellationToken);
        return response.IsSuccessStatusCode
            ? await response.Content.ReadFromJsonAsync<MeResponse>(cancellationToken)
            : null;
    }

    private static async Task<DateTimeOffset?> ReadLockedUntilAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            if (json.RootElement.TryGetProperty("lockedUntil", out var value) &&
                DateTimeOffset.TryParse(value.GetString(), CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out var until))
            {
                return until;
            }
        }
        catch (JsonException)
        {
        }

        return null;
    }

    private static async Task<string?> ReadErrorCodeAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        try
        {
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            return json.RootElement.TryGetProperty("code", out var code) ? code.GetString() : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private static string? DeviceName(string? userAgent) =>
        string.IsNullOrWhiteSpace(userAgent) ? null : userAgent[..Math.Min(userAgent.Length, 200)];
}
