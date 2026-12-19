using Erp.Contracts.Ui;

namespace Erp.Application.Ui;

public sealed class UiPreferenceValidationException(string message) : Exception(message);

/// <summary>ذخیره‌سازی ترجیحات UI با مالکیت userId (که سرور تعیین می‌کند).</summary>
public interface IUiPreferencesStore
{
    Task<IReadOnlyList<UiGridViewDto>> ListGridViewsAsync(int userId, string? gridKey, CancellationToken cancellationToken);
    Task<UiGridViewDto> SaveGridViewAsync(int userId, SaveUiGridViewRequest request, CancellationToken cancellationToken);
    Task<bool> DeleteGridViewAsync(int userId, int id, CancellationToken cancellationToken);
    Task<IReadOnlyList<UiPinnedRecordDto>> ListPinsAsync(int userId, CancellationToken cancellationToken);
    Task<UiPinnedRecordDto> PinAsync(int userId, PinUiRecordRequest request, CancellationToken cancellationToken);
    Task<bool> UnpinAsync(int userId, int id, CancellationToken cancellationToken);
}
