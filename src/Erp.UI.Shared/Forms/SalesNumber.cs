using System.Globalization;
using Erp.UI.Shared.Desktop.State;

namespace Erp.UI.Shared.Forms;

/// <summary>Localizes editable numeric text without changing lookup identifiers.</summary>
internal static class SalesNumber
{
    public static string Normalize(string? text) => string.Concat((text ?? "").Select(c => c switch
    {
        >= '۰' and <= '۹' => (char)('0' + c - '۰'),
        >= '٠' and <= '٩' => (char)('0' + c - '٠'),
        '٫' => '.',
        '٬' => ',',
        _ => c
    }));

    public static bool TryQuantity(string? text, out decimal value)
    {
        var normalized = Normalize(text).Trim().Replace(",", "", StringComparison.Ordinal);
        return decimal.TryParse(normalized, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out value)
            && value > 0 && value <= 99999999999999.9999m && decimal.Round(value, 4) == value;
    }

    public static string Format(decimal value) => PersianDigits.Format(value.ToString("#,0.####", CultureInfo.GetCultureInfo("fa-IR")));
}
