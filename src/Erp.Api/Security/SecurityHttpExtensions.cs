using System.Security.Claims;
using Erp.Application.Security;

namespace Erp.Api.Security;

internal static class SecurityHttpExtensions
{
    public static Guid? UserId(this ClaimsPrincipal principal) =>
        Guid.TryParse(principal.FindFirstValue("sub"), out var id) ? id : null;

    public static RequestContext ToRequestContext(this HttpContext context) => new(
        context.Connection.RemoteIpAddress?.ToString(),
        context.Request.Headers.UserAgent.ToString(),
        context.Request.Headers["X-Device-Name"].ToString());

    public static string? CurrentRefreshToken(this HttpContext context)
    {
        var value = context.Request.Headers["X-Refresh-Token"].ToString();
        return string.IsNullOrWhiteSpace(value) ? null : value;
    }

    public static IResult Error(int status, string code, string message) =>
        Results.Json(new { code, message }, statusCode: status);
}
