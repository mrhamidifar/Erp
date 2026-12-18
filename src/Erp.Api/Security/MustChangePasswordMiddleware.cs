namespace Erp.Api.Security;

/// <summary>
/// Rejects every authenticated endpoint except change-password, me and logout while the token
/// still carries pwd_change=1. The API answers 403 password_change_required.
/// </summary>
public sealed class MustChangePasswordMiddleware(RequestDelegate next, IConfiguration configuration)
{
    private static readonly PathString[] AllowedPaths =
    [
        new("/api/auth/login"),
        new("/api/auth/refresh"),
        new("/api/auth/change-password"),
        new("/api/auth/logout"),
        new("/api/auth/logout-all"),
        new("/api/me"),
        new("/api/security/sessions")
    ];

    public async Task InvokeAsync(HttpContext context)
    {
        if (configuration.GetValue("Security:Enabled", true)
            && context.User.Identity?.IsAuthenticated == true
            && context.User.HasClaim("pwd_change", "1")
            && !AllowedPaths.Any(path => context.Request.Path.StartsWithSegments(path, StringComparison.OrdinalIgnoreCase)))
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                code = "password_change_required",
                message = "The password must be changed before using this endpoint."
            });
            return;
        }

        await next(context);
    }
}
