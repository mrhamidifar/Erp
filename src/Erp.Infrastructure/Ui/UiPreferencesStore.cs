using System.Text.Json;
using Erp.Application.Ui;
using Erp.Contracts.Ui;
using Erp.Domain.Ui;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Ui;

public sealed class UiPreferencesStore(UiPreferencesDbContext db) : IUiPreferencesStore
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public async Task<IReadOnlyList<UiGridViewDto>> ListGridViewsAsync(int userId, string? gridKey, CancellationToken cancellationToken)
    {
        var query = db.UserGridViews.AsNoTracking().Where(x => x.UserId == userId);
        if (!string.IsNullOrWhiteSpace(gridKey)) query = query.Where(x => x.GridKey == gridKey);
        var rows = await query.OrderBy(x => x.Name).ToListAsync(cancellationToken);
        return rows.Select(Map).ToList();
    }

    public async Task<UiGridViewDto> SaveGridViewAsync(int userId, SaveUiGridViewRequest request, CancellationToken cancellationToken)
    {
        var gridKey = request.GridKey?.Trim() ?? "";
        var name = request.Name?.Trim() ?? "";
        if (gridKey.Length == 0 || gridKey.Length > 100) throw new UiPreferenceValidationException("شناسه گرید معتبر نیست.");
        if (name.Length == 0 || name.Length > 100) throw new UiPreferenceValidationException("نام نما باید بین ۱ تا ۱۰۰ نویسه باشد.");
        var hidden = CleanList(request.HiddenColumns);
        var order = CleanList(request.ColumnOrder);
        var sort = string.IsNullOrWhiteSpace(request.SortProperty) ? null : request.SortProperty.Trim();
        if (sort is { Length: > 100 }) throw new UiPreferenceValidationException("فیلد سورت معتبر نیست.");
        var filters = CleanFilters(request.Filters);
        var hiddenJson = JsonSerializer.Serialize(hidden, Json);
        var orderJson = JsonSerializer.Serialize(order, Json);
        var filtersJson = filters is null ? null : JsonSerializer.Serialize(filters, Json);
        if (hiddenJson.Length > 4000 || orderJson.Length > 4000 || (filtersJson?.Length ?? 0) > 4000)
            throw new UiPreferenceValidationException("تنظیمات نمای انتخاب‌شده بیش از حد مجاز است.");

        var entity = await db.UserGridViews.SingleOrDefaultAsync(x => x.UserId == userId && x.GridKey == gridKey && x.Name == name, cancellationToken);
        if (entity is null)
        {
            entity = new UserGridView { UserId = userId, GridKey = gridKey, Name = name };
            db.UserGridViews.Add(entity);
        }
        entity.HiddenColumnsJson = hiddenJson;
        entity.ColumnOrderJson = orderJson;
        entity.SortProperty = sort;
        entity.SortDescending = request.SortDescending;
        entity.FiltersJson = filtersJson;
        await db.SaveChangesAsync(cancellationToken);
        return Map(entity);
    }

    public async Task<bool> DeleteGridViewAsync(int userId, int id, CancellationToken cancellationToken)
    {
        var entity = await db.UserGridViews.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (entity is null) return false;
        db.UserGridViews.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    public async Task<IReadOnlyList<UiPinnedRecordDto>> ListPinsAsync(int userId, CancellationToken cancellationToken)
    {
        var rows = await db.UserPinnedRecords.AsNoTracking().Where(x => x.UserId == userId).OrderBy(x => x.Title).ToListAsync(cancellationToken);
        return rows.Select(MapPin).ToList();
    }

    public async Task<UiPinnedRecordDto> PinAsync(int userId, PinUiRecordRequest request, CancellationToken cancellationToken)
    {
        var type = request.RecordType?.Trim() ?? "";
        var title = request.Title?.Trim() ?? "";
        if (type.Length == 0 || type.Length > 50) throw new UiPreferenceValidationException("نوع رکورد معتبر نیست.");
        if (request.RecordId <= 0) throw new UiPreferenceValidationException("شناسه رکورد معتبر نیست.");
        if (title.Length == 0 || title.Length > 256) throw new UiPreferenceValidationException("عنوان رکورد برای پین کردن معتبر نیست.");
        var subtitle = request.Subtitle?.Trim();
        if (subtitle is { Length: > 256 }) subtitle = subtitle[..256];

        var entity = await db.UserPinnedRecords.SingleOrDefaultAsync(x => x.UserId == userId && x.RecordType == type && x.RecordId == request.RecordId, cancellationToken);
        if (entity is null)
        {
            entity = new UserPinnedRecord { UserId = userId, RecordType = type, RecordId = request.RecordId };
            db.UserPinnedRecords.Add(entity);
        }
        entity.Title = title;
        entity.Subtitle = string.IsNullOrWhiteSpace(subtitle) ? null : subtitle;
        await db.SaveChangesAsync(cancellationToken);
        return MapPin(entity);
    }

    public async Task<bool> UnpinAsync(int userId, int id, CancellationToken cancellationToken)
    {
        var entity = await db.UserPinnedRecords.SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, cancellationToken);
        if (entity is null) return false;
        db.UserPinnedRecords.Remove(entity);
        await db.SaveChangesAsync(cancellationToken);
        return true;
    }

    private static List<string> CleanList(IReadOnlyList<string>? values)
    {
        if (values is null) return [];
        if (values.Count > 100) throw new UiPreferenceValidationException("تعداد ستون‌های نما بیش از حد مجاز است.");
        var result = new List<string>();
        foreach (var value in values)
        {
            var cleaned = value?.Trim() ?? "";
            if (cleaned.Length == 0) continue;
            if (cleaned.Length > 100) throw new UiPreferenceValidationException("عنوان ستون معتبر نیست.");
            if (!result.Contains(cleaned, StringComparer.Ordinal)) result.Add(cleaned);
        }
        return result;
    }

    private static Dictionary<string, string>? CleanFilters(IReadOnlyDictionary<string, string>? filters)
    {
        if (filters is null || filters.Count == 0) return null;
        if (filters.Count > 50) throw new UiPreferenceValidationException("تعداد فیلترهای نما بیش از حد مجاز است.");
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (key, value) in filters)
        {
            if (string.IsNullOrWhiteSpace(key) || key.Length > 100) throw new UiPreferenceValidationException("کلید فیلتر معتبر نیست.");
            var text = value ?? "";
            if (text.Length > 500) throw new UiPreferenceValidationException("مقدار فیلتر معتبر نیست.");
            result[key] = text;
        }
        return result;
    }

    private static UiGridViewDto Map(UserGridView entity) => new(
        entity.Id,
        entity.GridKey,
        entity.Name,
        ParseList(entity.HiddenColumnsJson),
        ParseList(entity.ColumnOrderJson),
        entity.SortProperty,
        entity.SortDescending,
        string.IsNullOrWhiteSpace(entity.FiltersJson) ? null : JsonSerializer.Deserialize<Dictionary<string, string>>(entity.FiltersJson, Json));

    private static IReadOnlyList<string> ParseList(string? json)
    {
        if (string.IsNullOrWhiteSpace(json)) return [];
        try { return JsonSerializer.Deserialize<List<string>>(json, Json) ?? []; }
        catch (JsonException) { return []; }
    }

    private static UiPinnedRecordDto MapPin(UserPinnedRecord entity) =>
        new(entity.Id, entity.RecordType, entity.RecordId, entity.Title, entity.Subtitle);
}
