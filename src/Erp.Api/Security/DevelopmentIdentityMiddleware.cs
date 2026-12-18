using System.Globalization;
using System.Security.Claims;
using Erp.Contracts.Security;

namespace Erp.Api.Security;

/// <summary>Explicit opt-out only: a fixed development actor with no database dependency.</summary>
public sealed class DevelopmentIdentityMiddleware(RequestDelegate next, IConfiguration configuration)
{
    public static MeResponse Profile { get; } = new(
        1, "development", "Development administrator", ["administrator"], [], 0, false, 0, 0);

    public async Task InvokeAsync(HttpContext context)
    {
        if (!configuration.GetValue("Security:Enabled", true))
        {
            context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [
                new Claim("sub", Profile.Id.ToString(CultureInfo.InvariantCulture)),
                new Claim("name", Profile.UserName),
                new Claim("role", "administrator")
            ], "DevelopmentBypass", "name", "role"));
        }

        await next(context);
    }
}
