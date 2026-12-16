namespace Erp.UI.Shared.Sales;

/// <summary>رویداد تغییر دادهٔ فروش برای رفرش خودکار پنجره‌های باز (ERP-074-9)؛ scoped در طول session.</summary>
public interface ISalesChangeNotifier
{
    event Action? Changed;
    void NotifyChanged();
}

/// <summary>پیاده‌سازی پیش‌فرض درون‌حافظه‌ای (scoped؛ قابل جایگزینی با نسخهٔ توزیع‌شده/سرور-محور).</summary>
public sealed class SalesChangeNotifier : ISalesChangeNotifier
{
    public event Action? Changed;

    public void NotifyChanged() => Changed?.Invoke();
}
