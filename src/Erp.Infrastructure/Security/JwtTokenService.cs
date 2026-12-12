using System.Globalization;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Issues short-lived access tokens. Claims consumed by the API: sub, name, display_name,
/// role (repeated), pwd_change and pv (permission version at issue time).
/// </summary>
public sealed class JwtTokenService(JwtOptions options, TimeProvider clock)
{
    public string Create(ApplicationUser user, IEnumerable<string> roles, bool mustChangePassword, long permissionVersion, int lifetimeMinutes)
    {
        ArgumentNullException.ThrowIfNull(user);
        ArgumentNullException.ThrowIfNull(roles);
        if (lifetimeMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lifetimeMinutes));
        }

        var now = clock.GetUtcNow().UtcDateTime;
        var claims = new List<Claim>
        {
            new("sub", user.Id.ToString()),
            new("name", user.UserName ?? ""),
            new("display_name", user.DisplayName),
            new("pwd_change", mustChangePassword ? "1" : "0"),
            new("pv", permissionVersion.ToString(CultureInfo.InvariantCulture))
        };
        foreach (var role in roles)
        {
            claims.Add(new Claim("role", role));
        }

        var descriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Issuer = options.Issuer,
            Audience = options.Audience,
            IssuedAt = now,
            NotBefore = now,
            Expires = now.AddMinutes(lifetimeMinutes),
            SigningCredentials = new SigningCredentials(options.CreateSigningKey(), SecurityAlgorithms.HmacSha256)
        };
        return new JwtSecurityTokenHandler().CreateEncodedJwt(descriptor);
    }
}
