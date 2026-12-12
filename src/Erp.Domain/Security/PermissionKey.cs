namespace Erp.Domain.Security;

public static class PermissionKey
{
    public static bool IsValidCode(string? code) => !string.IsNullOrEmpty(code)
        && code.All(c => c is >= 'a' and <= 'z' or >= '0' and <= '9' or '_');
}
