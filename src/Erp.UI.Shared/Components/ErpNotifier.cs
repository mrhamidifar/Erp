using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace Erp.UI.Shared.Components;

/// <summary>ERP-074-15: اعلان سراسری یکدست (موفق/خطا/هشدار/اطلاع) برای همهٔ فرم‌ها و پنجره‌ها.</summary>
public interface IErpNotifier
{
    void Success(string message);
    void Error(string message);
    void Warning(string message);
    void Info(string message);
}

/// <summary>پیاده‌سازی روی MudBlazor ISnackbar؛ در نبود SnackbarProvider بی‌صدا است.</summary>
public sealed class MudErpNotifier(ISnackbar? snackbar = null) : IErpNotifier
{
    public void Success(string message) => Show(message, Severity.Success);
    public void Error(string message) => Show(message, Severity.Error);
    public void Warning(string message) => Show(message, Severity.Warning);
    public void Info(string message) => Show(message, Severity.Info);

    private void Show(string message, Severity severity)
    {
        if (snackbar is null || string.IsNullOrWhiteSpace(message)) return;
        snackbar.Add(message, severity, options => { options.ShowCloseIcon = true; options.VisibleStateDuration = 4000; });
    }
}
