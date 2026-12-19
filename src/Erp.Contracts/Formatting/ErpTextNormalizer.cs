namespace Erp.Contracts.Formatting;

/// <summary>Shared normalization for user-entered text/numbers (Persian/Arabic digits and numeric separators) without changing identifiers.</summary>
public static class ErpTextNormalizer
{
    public static string Normalize(string? text) => string.Concat((text ?? "").Select(c => c switch
    {
        >= '۰' and <= '۹' => (char)('0' + c - '۰'),
        >= '٠' and <= '٩' => (char)('0' + c - '٠'),
        '٫' => '.',
        '٬' => ',',
        _ => c
    }));

    public static string NormalizeDigits(string? text) => string.Concat((text ?? "").Select(c => c switch
    {
        >= '۰' and <= '۹' => (char)('0' + c - '۰'),
        >= '٠' and <= '٩' => (char)('0' + c - '٠'),
        _ => c
    }));
}
