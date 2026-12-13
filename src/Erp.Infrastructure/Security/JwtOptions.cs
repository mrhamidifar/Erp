using System.Text;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Erp.Infrastructure.Security;

/// <summary>
/// JWT signing configuration. The key is never stored in source control: it comes from
/// user-secrets in development or an environment variable in production.
/// </summary>
public sealed class JwtOptions
{
    public const string SectionName = "Security:Jwt";
    public const int MinimumKeyBytes = 32;

    public string Issuer { get; set; } = "Erp";
    public string Audience { get; set; } = "Erp";
    public string SigningKey { get; set; } = "";

    public static JwtOptions FromConfiguration(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);
        var options = configuration.GetSection(SectionName).Get<JwtOptions>() ?? new JwtOptions();
        Validate(options);
        return options;
    }

    public static void Validate(JwtOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        if (Encoding.UTF8.GetByteCount(options.SigningKey) < MinimumKeyBytes)
        {
            throw new InvalidOperationException(
                $"{SectionName}:SigningKey must be at least {MinimumKeyBytes} bytes. " +
                "Configure it in user-secrets for development or in an environment variable for production.");
        }

        if (string.IsNullOrWhiteSpace(options.Issuer) || string.IsNullOrWhiteSpace(options.Audience))
        {
            throw new InvalidOperationException($"{SectionName}:Issuer and {SectionName}:Audience must be configured.");
        }
    }

    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(SigningKey));
}
