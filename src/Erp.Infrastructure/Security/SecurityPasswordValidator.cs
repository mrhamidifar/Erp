using Erp.Application.Security;
using Microsoft.AspNetCore.Identity;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Enforces the password rules that must follow the live security settings rather than the
/// process-wide Identity options: minimum length and a small vendored list of common passwords.
/// </summary>
public sealed class SecurityPasswordValidator(ISecuritySettings settings) : IPasswordValidator<ApplicationUser>
{
    private const int MaximumLength = 128;

    private static readonly HashSet<string> CommonPasswords = new(StringComparer.OrdinalIgnoreCase)
    {
        "password", "password1", "password123", "123456", "12345678", "123456789", "qwerty", "qwerty123",
        "abc123", "letmein", "welcome", "welcome1", "admin", "admin123", "iloveyou", "monkey", "dragon",
        "111111", "000000", "changeme", "secret", "master", "sunshine", "princess", "football"
    };

    public async Task<IdentityResult> ValidateAsync(UserManager<ApplicationUser> manager, ApplicationUser user, string? password)
    {
        ArgumentNullException.ThrowIfNull(manager);
        ArgumentNullException.ThrowIfNull(user);
        var errors = new List<IdentityError>();
        var minimum = int.Parse(await settings.GetAsync("PasswordMinLength"), System.Globalization.CultureInfo.InvariantCulture);
        if (string.IsNullOrEmpty(password) || password.Length < minimum)
        {
            errors.Add(new IdentityError { Code = "PasswordTooShort", Description = $"Password must be at least {minimum} characters." });
        }

        if (password is { Length: > MaximumLength })
        {
            errors.Add(new IdentityError { Code = "PasswordTooLong", Description = $"Password must be at most {MaximumLength} characters." });
        }

        if (password is not null && CommonPasswords.Contains(password))
        {
            errors.Add(new IdentityError { Code = "PasswordTooCommon", Description = "Password is too common." });
        }

        return errors.Count == 0 ? IdentityResult.Success : IdentityResult.Failed([.. errors]);
    }
}
