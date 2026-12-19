namespace Erp.Contracts.Ui;

/// <summary>نمای ذخیره‌شدهٔ گرید برای کاربر جاری (بدون userId؛ مالکیت از هویت سرور می‌آید).</summary>
public sealed record UiGridViewDto(
    int Id,
    string GridKey,
    string Name,
    IReadOnlyList<string> HiddenColumns,
    IReadOnlyList<string> ColumnOrder,
    string? SortProperty,
    bool SortDescending,
    IReadOnlyDictionary<string, string>? Filters);

public sealed record SaveUiGridViewRequest(
    string GridKey,
    string Name,
    IReadOnlyList<string>? HiddenColumns = null,
    IReadOnlyList<string>? ColumnOrder = null,
    string? SortProperty = null,
    bool SortDescending = false,
    IReadOnlyDictionary<string, string>? Filters = null);

public sealed record UiPinnedRecordDto(int Id, string RecordType, int RecordId, string Title, string? Subtitle);

public sealed record PinUiRecordRequest(string RecordType, int RecordId, string Title, string? Subtitle = null);

/// <summary>قرارداد افزایشی ترجیحات UI؛ پیاده‌سازی‌ها/کلاینت‌ها هیچ‌گاه userId نمی‌فرستند.</summary>
public interface IUiPreferencesApi
{
    Task<IReadOnlyList<UiGridViewDto>> GetGridViewsAsync(string? gridKey = null, CancellationToken cancellationToken = default);
    Task<UiGridViewDto> SaveGridViewAsync(SaveUiGridViewRequest request, CancellationToken cancellationToken = default);
    Task DeleteGridViewAsync(int id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UiPinnedRecordDto>> GetPinnedAsync(CancellationToken cancellationToken = default);
    Task<UiPinnedRecordDto> PinAsync(PinUiRecordRequest request, CancellationToken cancellationToken = default);
    Task UnpinAsync(int id, CancellationToken cancellationToken = default);
}
