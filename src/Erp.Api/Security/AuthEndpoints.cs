using System.Globalization;
using System.Security.Claims;
using Erp.Application.Security;
using Erp.Contracts.Security;

namespace Erp.Api.Security;

public static class AuthEndpoints
{
    public static void MapAuthEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var auth = app.MapGroup("/api/auth").WithTags("Auth");

        if (app.ServiceProvider.GetRequiredService<IConfiguration>().GetValue("Security:Enabled", true))
        {
            auth.MapPost("/login", async (LoginRequest? request, IAuthService service, HttpContext http, CancellationToken ct) =>
            {
                if (request is null)
                {
                    return SecurityHttpExtensions.Error(StatusCodes.Status400BadRequest, "invalid_request", "A login payload is required.");
                }

                var result = await service.LoginAsync(request, http.ToRequestContext(), ct);
                return result.Status switch
                {
                    LoginStatus.Success => Results.Ok(result.Response),
                    LoginStatus.Inactive => SecurityHttpExtensions.Error(StatusCodes.Status403Forbidden, "inactive", "The account is inactive."),
                    LoginStatus.LockedOut => Results.Json(new
                    {
                        code = "locked_out",
                        message = "The account is locked after repeated failed sign-ins.",
                        lockedUntil = result.LockedUntil?.ToString("O", CultureInfo.InvariantCulture)
                    }, statusCode: StatusCodes.Status423Locked),
                    _ => SecurityHttpExtensions.Error(StatusCodes.Status401Unauthorized, "invalid_credentials", "The user name or password is incorrect.")
                };
            }).AllowAnonymous();

            auth.MapPost("/refresh", async (RefreshRequest? request, IAuthService service, HttpContext http, CancellationToken ct) =>
            {
                if (request is null || string.IsNullOrWhiteSpace(request.RefreshToken))
                {
                    return SecurityHttpExtensions.Error(StatusCodes.Status401Unauthorized, "refresh_invalid", "The refresh token is invalid.");
                }

                var tokens = await service.RefreshAsync(request.RefreshToken, http.ToRequestContext(), ct);
                return tokens is null
                    ? SecurityHttpExtensions.Error(StatusCodes.Status401Unauthorized, "refresh_invalid", "The refresh token is invalid or expired.")
                    : Results.Ok(tokens);
            }).AllowAnonymous();

            auth.MapPost("/logout", async (LogoutRequest? request, ClaimsPrincipal principal, IAuthService service, CancellationToken ct) =>
            {
                if (principal.UserId() is { } userId && request?.RefreshToken is { Length: > 0 } refreshToken)
                {
                    await service.LogoutAsync(userId, refreshToken, ct);
                }

                return Results.NoContent();
            }).RequireAuthorization();

            auth.MapPost("/logout-all", async (ClaimsPrincipal principal, IAuthService service, CancellationToken ct) =>
            {
                if (principal.UserId() is not { } userId)
                {
                    return Results.Unauthorized();
                }

                await service.LogoutAllAsync(userId, ct);
                return Results.NoContent();
            }).RequireAuthorization();

            auth.MapPost("/change-password", async (ChangePasswordRequest? request, ClaimsPrincipal principal, IAuthService service, CancellationToken ct) =>
            {
                if (request is null || principal.UserId() is not { } userId)
                {
                    return Results.BadRequest();
                }

                var result = await service.ChangePasswordAsync(userId, request, ct);
                return result.Status switch
                {
                    ChangePasswordStatus.Success => Results.NoContent(),
                    ChangePasswordStatus.InvalidCurrentPassword => SecurityHttpExtensions.Error(
                        StatusCodes.Status400BadRequest, "invalid_current_password", "The current password is incorrect."),
                    _ => Results.Json(new { code = "password_rejected", message = "The password was rejected.", errors = result.Errors },
                        statusCode: StatusCodes.Status400BadRequest)
                };
            }).RequireAuthorization();
        }
        else
        {
            foreach (var endpoint in new[] { "login", "refresh", "logout", "logout-all", "change-password" })
            {
                auth.MapPost($"/{endpoint}", () => SecurityHttpExtensions.Error(
                    StatusCodes.Status503ServiceUnavailable, "security_disabled", "Authentication is disabled."))
                    .AllowAnonymous();
            }
            app.MapGet("/api/me", () => Results.Ok(DevelopmentIdentityMiddleware.Profile))
                .RequireAuthorization().WithTags("Auth");
            return;
        }

        app.MapGet("/api/me", async (ClaimsPrincipal principal, IMeService service, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId)
            {
                return Results.Unauthorized();
            }

            var profile = await service.GetAsync(userId, ct);
            return profile is null ? Results.NotFound() : Results.Ok(profile);
        }).RequireAuthorization().WithTags("Auth");

        var sessions = app.MapGroup("/api/security/sessions").WithTags("Sessions");
        sessions.MapGet("", async (ClaimsPrincipal principal, HttpContext http, ISessionService service, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId)
            {
                return Results.Unauthorized();
            }

            var list = await service.ListAsync(userId, http.CurrentRefreshToken(), ct);
            return Results.Ok(list);
        }).RequireAuthorization();

        sessions.MapDelete("/{id:int}", async (int id, ClaimsPrincipal principal, ISessionService service, CancellationToken ct) =>
        {
            if (principal.UserId() is not { } userId)
            {
                return Results.Unauthorized();
            }

            return await service.RevokeAsync(userId, id, ct) ? Results.NoContent() : Results.NotFound();
        }).RequireAuthorization();
    }
}
