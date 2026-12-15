using Microsoft.JSInterop;

namespace Erp.UI.Shared.Export;

/// <summary>پل مرورگری خروجی‌ها: دانلود فایل و چاپ از طریق ماژول JS موجود شل (erp-desktop.js) — بدون فایل JS جدید.</summary>
public static class ErpBrowserIo
{
    private const string ModulePath = "/_content/Erp.UI.Shared/js/erp-desktop.js";

    public static async Task<bool> DownloadAsync(IJSRuntime js, ErpBrowserFile file)
    {
        try
        {
            var module = await js.InvokeAsync<IJSObjectReference>("import", ModulePath);
            if (module is null) return false;
            await module.InvokeVoidAsync("downloadFile", file.FileName, file.MimeType, Convert.ToBase64String(file.Bytes));
            return true;
        }
        catch (Exception ex) when (ex is JSException or InvalidOperationException or JSDisconnectedException or null)
        {
            return false;
        }
        catch (NullReferenceException)
        {
            return false;
        }
    }
}
