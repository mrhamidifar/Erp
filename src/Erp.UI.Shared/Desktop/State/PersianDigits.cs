namespace Erp.UI.Shared.Desktop.State;

/// <summary>Converts display text only; never use for input values or identifiers.</summary>
public static class PersianDigits
{
    public static string Format(string text) => string.Concat(text.Select(c =>
        c is >= '0' and <= '9' ? "۰۱۲۳۴۵۶۷۸۹"[c - '0'] : c));
}
