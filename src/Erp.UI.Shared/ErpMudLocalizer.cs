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
        ["MudPicker_NextMonth"] = "ماه بعد",
        ["MudTimePicker_Open"] = "باز کردن ساعت",
        ["MudColorPicker_Open"] = "باز کردن رنگ",
        ["MudInput_Clear"] = "پاک‌کردن",
        ["MudPicker_Clear"] = "پاک‌کردن",
        ["MudDataGrid_Clear"] = "پاک‌کردن",
        ["MudDataGrid_ClearFilter"] = "پاک‌کردن فیلتر",
        ["MudDataGrid_OpenFilters"] = "باز کردن فیلترها",
        ["MudDataGrid_AddFilter"] = "افزودن فیلتر",
        ["MudDataGrid_RemoveFilter"] = "حذف فیلتر",
        ["MudDataGrid_Filter"] = "فیلتر",
        ["MudDataGrid_FilterValue"] = "مقدار فیلتر",
        ["MudDataGrid_Sort"] = "مرتب‌سازی",
        ["MudDataGrid_ShowColumnOptions"] = "گزینه‌های ستون",
        ["MudDataGrid_Hide"] = "پنهان کردن",
        ["MudDataGrid_Reset"] = "بازنشانی",
        ["MudDataGrid_Resize"] = "تغییر اندازهٔ ستون",
        ["MudDataGridPager_FirstPage"] = "صفحهٔ اول",
        ["MudDataGridPager_PreviousPage"] = "صفحهٔ قبل",
        ["MudDataGridPager_NextPage"] = "صفحهٔ بعد",
        ["MudDataGridPager_LastPage"] = "صفحهٔ آخر",
        ["MudPagination_FirstPage"] = "صفحهٔ اول",
        ["MudPagination_PreviousPage"] = "صفحهٔ قبل",
        ["MudPagination_NextPage"] = "صفحهٔ بعد",
        ["MudPagination_LastPage"] = "صفحهٔ آخر",
        ["MudTablePager_FirstPage"] = "صفحهٔ اول",
        ["MudTablePager_PreviousPage"] = "صفحهٔ قبل",
        ["MudTablePager_NextPage"] = "صفحهٔ بعد",
        ["MudTablePager_LastPage"] = "صفحهٔ آخر",
        ["MudDataGrid_Unsort"] = "لغو مرتب‌سازی",
        ["MudDialog_Close"] = "بستن",
        ["MudAlert_Close"] = "بستن",
        ["MudChip_Close"] = "بستن"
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
