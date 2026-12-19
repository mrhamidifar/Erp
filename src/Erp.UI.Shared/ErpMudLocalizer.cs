using System.Globalization;
using Microsoft.Extensions.Localization;

namespace Erp.UI.Shared;

/// <summary>ترجمه‌های فارسی کنترل‌های MudBlazor (به‌ویژه برچسب‌های aria تقویم).</summary>
public sealed class ErpMudLocalizer : MudBlazor.MudLocalizer
{
    private static readonly IReadOnlyDictionary<string, string> Translations = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["MudBaseDatePicker_PrevMonth"] = "ماه قبل",
        ["MudBaseDatePicker_NextMonth"] = "ماه بعد",
        ["MudBaseDatePicker_PrevYear"] = "سال قبل",
        ["MudBaseDatePicker_NextYear"] = "سال بعد",
        ["MudBaseDatePicker_Open"] = "باز کردن تقویم",
        ["MudBaseDatePicker_Year"] = "سال",
        ["MudPicker_Open"] = "باز کردن",
        ["MudPicker_PrevMonth"] = "ماه قبل",
        ["MudPicker_NextMonth"] = "ماه بعد"
    };

    public override LocalizedString this[string key] =>
        Translations.TryGetValue(key, out var value)
            ? new LocalizedString(key, value, resourceNotFound: false)
            : new LocalizedString(key, key, resourceNotFound: true);

    public override LocalizedString this[string key, params object[] arguments] =>
        Translations.TryGetValue(key, out var value)
            ? new LocalizedString(key, string.Format(CultureInfo.InvariantCulture, value, arguments), resourceNotFound: false)
            : new LocalizedString(key, key, resourceNotFound: true);
}
