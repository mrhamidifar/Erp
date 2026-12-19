using Erp.App.Web.Security;
using Erp.Contracts.Ui;

namespace Erp.App.Web.Ui;

public sealed class BffUiPreferencesApi(BffApiClient api) : IUiPreferencesApi
{
    public async Task<IReadOnlyList<UiGridViewDto>> GetGridViewsAsync(string? gridKey = null, CancellationToken cancellationToken = default)
    {
        var path = "/api/ui/grid-views" + (string.IsNullOrWhiteSpace(gridKey) ? "" : "?gridKey=" + Uri.EscapeDataString(gridKey));
        var result = await api.GetAsync<List<UiGridViewDto>>(path, cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("دریافت نماهای ذخیره‌شده", result.StatusCode, result.ErrorCode, result.ErrorMessage);
        return result.Value;
    }

    public async Task<UiGridViewDto> SaveGridViewAsync(SaveUiGridViewRequest request, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync<UiGridViewDto>(HttpMethod.Post, "/api/ui/grid-views", request, cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("ذخیرهٔ نما", result.StatusCode, result.ErrorCode, result.ErrorMessage);
        return result.Value;
    }

    public async Task DeleteGridViewAsync(int id, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync(HttpMethod.Delete, $"/api/ui/grid-views/{id}", null, cancellationToken);
        if (!result.Success) throw Failure("حذف نما", result.StatusCode, result.ErrorCode, result.ErrorMessage);
    }

    public async Task<IReadOnlyList<UiPinnedRecordDto>> GetPinnedAsync(CancellationToken cancellationToken = default)
    {
        var result = await api.GetAsync<List<UiPinnedRecordDto>>("/api/ui/pins", cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("دریافت علاقه‌مندی‌ها", result.StatusCode, result.ErrorCode, result.ErrorMessage);
        return result.Value;
    }

    public async Task<UiPinnedRecordDto> PinAsync(PinUiRecordRequest request, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync<UiPinnedRecordDto>(HttpMethod.Post, "/api/ui/pins", request, cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("پین کردن رکورد", result.StatusCode, result.ErrorCode, result.ErrorMessage);
        return result.Value;
    }

    public async Task UnpinAsync(int id, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync(HttpMethod.Delete, $"/api/ui/pins/{id}", null, cancellationToken);
        if (!result.Success) throw Failure("حذف پین", result.StatusCode, result.ErrorCode, result.ErrorMessage);
    }

    private static InvalidOperationException Failure(string action, int statusCode, string? errorCode, string? errorMessage)
    {
        if (errorCode == "ui_preference_validation" && !string.IsNullOrWhiteSpace(errorMessage) &&
            errorMessage.Any(c => c is >= '\u0600' and <= '\u06FF'))
            return new InvalidOperationException(errorMessage);
        if (errorCode == "ui_preferences_unavailable" && !string.IsNullOrWhiteSpace(errorMessage) &&
            errorMessage.Any(c => c is >= '\u0600' and <= '\u06FF'))
            return new InvalidOperationException($"{action} انجام نشد: {errorMessage}");
        var reason = statusCode switch
        {
            400 => "اطلاعات درخواست معتبر نیست.",
            401 => "احراز هویت لازم است.",
            403 => "دسترسی لازم وجود ندارد.",
            404 => "مورد درخواستی یافت نشد.",
            >= 500 => "خطای سرور؛ لطفاً دوباره تلاش کنید.",
            _ => "انجام درخواست ناموفق بود."
        };
        return new InvalidOperationException($"{action} انجام نشد: {reason}");
    }
}
