using Erp.Application.Ui;
using Erp.Contracts.Ui;
using Erp.Infrastructure.Ui;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Tests;

public sealed class UiPreferencesStoreTests
{
    private static async Task<(SqliteConnection Connection, UiPreferencesDbContext Db, UiPreferencesStore Store)> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<UiPreferencesDbContext>().UseSqlite(connection).Options;
        var db = new UiPreferencesDbContext(options);
        await db.Database.EnsureCreatedAsync();
        return (connection, db, new UiPreferencesStore(db));
    }

    [Fact]
    public async Task Grid_view_persists_all_fields_and_isolates_owners()
    {
        var (connection, db, store) = await CreateAsync();
        await using var _ = connection;
        await using var __ = db;

        var saved = await store.SaveGridViewAsync(7, new SaveUiGridViewRequest(
            "sales-order-list", "نمای من", ["ستون ب"], ["ستون ب", "ستون الف"], "OrderNumber", true,
            new Dictionary<string, string> { ["orderNumber"] = "05268", ["dateFrom"] = "2026-12-01" }), default);
        Assert.True(saved.Id > 0);
        Assert.Equal("نمای من", saved.Name);
        Assert.Equal(["ستون ب"], saved.HiddenColumns);
        Assert.Equal(["ستون ب", "ستون الف"], saved.ColumnOrder);
        Assert.Equal("OrderNumber", saved.SortProperty);
        Assert.True(saved.SortDescending);
        Assert.Equal("05268", saved.Filters!["orderNumber"]);

        var owner = Assert.Single(await store.ListGridViewsAsync(7, "sales-order-list", default));
        Assert.Equal(saved.Id, owner.Id);
        Assert.Empty(await store.ListGridViewsAsync(8, "sales-order-list", default));

        var updated = await store.SaveGridViewAsync(7, new SaveUiGridViewRequest("sales-order-list", "نمای من", [], [], "Id", false, null), default);
        Assert.Equal(saved.Id, updated.Id);
        Assert.Single(await store.ListGridViewsAsync(7, "sales-order-list", default));
        Assert.Equal("Id", updated.SortProperty);

        Assert.False(await store.DeleteGridViewAsync(8, saved.Id, default));
        Assert.Single(await store.ListGridViewsAsync(7, "sales-order-list", default));
        Assert.True(await store.DeleteGridViewAsync(7, saved.Id, default));
        Assert.Empty(await store.ListGridViewsAsync(7, "sales-order-list", default));

        var deleted = await db.UserGridViews.IgnoreQueryFilters().SingleAsync(x => x.Id == saved.Id);
        Assert.NotNull(deleted.DeletedAt);
        Assert.NotEqual(default, deleted.CreatedAt);
        Assert.NotNull(deleted.ModifiedAt);
    }

    [Fact]
    public async Task Pinned_records_persist_upsert_and_isolate_owners()
    {
        var (connection, db, store) = await CreateAsync();
        await using var _ = connection;
        await using var __ = db;

        var pinned = await store.PinAsync(11, new PinUiRecordRequest("sales-order", 42, "سفارش ۰۵۲۶۸۰۰۰۱", "مشتری"), default);
        Assert.True(pinned.Id > 0);
        Assert.Equal(42, pinned.RecordId);
        Assert.Single(await store.ListPinsAsync(11, default));
        Assert.Empty(await store.ListPinsAsync(12, default));

        var updated = await store.PinAsync(11, new PinUiRecordRequest("sales-order", 42, "سفارش ۰۵۲۶۸۰۰۰۲", "مشتری دوم"), default);
        Assert.Equal(pinned.Id, updated.Id);
        Assert.Equal("سفارش ۰۵۲۶۸۰۰۰۲", Assert.Single(await store.ListPinsAsync(11, default)).Title);

        Assert.False(await store.UnpinAsync(12, pinned.Id, default));
        Assert.Single(await store.ListPinsAsync(11, default));
        Assert.True(await store.UnpinAsync(11, pinned.Id, default));
        Assert.Empty(await store.ListPinsAsync(11, default));
        var deleted = await db.UserPinnedRecords.IgnoreQueryFilters().SingleAsync(x => x.Id == pinned.Id);
        Assert.NotNull(deleted.DeletedAt);
    }

    [Fact]
    public async Task Invalid_preference_payload_is_rejected()
    {
        var (connection, db, store) = await CreateAsync();
        await using var _ = connection;
        await using var __ = db;
        await Assert.ThrowsAsync<UiPreferenceValidationException>(() => store.SaveGridViewAsync(1, new SaveUiGridViewRequest("grid", " ", null, null), default));
        await Assert.ThrowsAsync<UiPreferenceValidationException>(() => store.PinAsync(1, new PinUiRecordRequest("sales-order", 0, "x"), default));
    }
}
