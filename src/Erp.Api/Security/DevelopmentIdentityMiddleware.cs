using System.Globalization;
using System.Security.Claims;
using Erp.Application.Security;

namespace Erp.Api.Security;

/// <summary>Explicit opt-out only. The identity always comes from the existing database admin.</summary>
public sealed class DevelopmentIdentityMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public async Task InvokeAsync(HttpContext context, IDevelopmentAdminResolver resolver)
    {
        if (!configuration.GetValue("Security:Enabled", true))
        {
            var admin = await resolver.ResolveAsync(context.RequestAborted);
            if (admin is null)
            {
                context.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                await context.Response.WriteAsJsonAsync(new { code = "development_admin_unavailable", message = "An active existing bootstrap administrator is required for the development bypass." });
                return;
            }

            var claims = new List<Claim>
            {
                new("sub", admin.Id.ToString(CultureInfo.InvariantCulture)),
                new("name", admin.UserName)
            };
            claims.AddRange(admin.Roles.Select(role => new Claim("role", role)));
            context.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "DevelopmentBypass", "name", "role"));
        }

        await next(context);
    }
}
