using Erp.Application.Sales;
using Erp.Contracts.Sales;
using Erp.Domain.Sales;
using Erp.Infrastructure.Sales;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Tests;

public sealed class SalesOrderFilterStoreTests
{
    private static async Task<(SqliteConnection Connection, SalesDbContext Db, SalesOrderStore Store)> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var db = new SalesDbContext(new DbContextOptionsBuilder<SalesDbContext>().UseSqlite(connection).Options);
        // The sales model references the audit principal security.User (reference-only; not part of the create script).
        // Create the referenced table first, then execute the generated model script.
        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "CREATE TABLE \"User\" (\"Id\" INTEGER NOT NULL PRIMARY KEY);\n" + db.Database.GenerateCreateScript();
            await cmd.ExecuteNonQueryAsync();
        }
        // Reference rows (SalesType, Unit, OrderStatus) are part of the model's seed in the create script.
        if (!await db.Statuses.AnyAsync()) db.Statuses.AddRange(new OrderStatus { Id = 1, Code = "registered", Title = "ثبت شده" }, new OrderStatus { Id = 2, Code = "approved", Title = "تأیید شده" });
        if (!await db.SalesTypes.AnyAsync()) db.SalesTypes.Add(new SalesType { Id = 1, Code = "01", Title = "فروش" });
        if (!await db.Units.AnyAsync()) db.Units.Add(new Unit { Id = 1, Code = "1", Title = "عدد" });
        await db.SaveChangesAsync();
        if (!await db.Statuses.AnyAsync(x => x.Id == 2))
        {
            db.Statuses.Add(new OrderStatus { Id = 2, Code = "approved", Title = "تأیید شده" });
            await db.SaveChangesAsync();
        }
        // 105 disposable orders (>100) with leading-zero numbers, three customers, two groups, two statuses, quantities 1..105.
        for (var i = 1; i <= 105; i++)
        {
            var customer = i % 3 == 0 ? 103L : i % 3 == 1 ? 101L : 102L;
            var customerName = customer == 101 ? "آقای الف" : customer == 102 ? "خانم ب" : "شرکت ج";
            db.Orders.Add(new SalesOrder
            {
                OrderNumber = $"05274{i:0000}", CustomerId = customer, CustomerName = customerName,
                HeaderProductGroupId = i % 2 == 0 ? 12L : 11L, OrderDate = new DateOnly(2026, 11, 1).AddDays(i % 30),
                SalesTypeId = 1, OrderStatusId = i % 5 == 0 ? 2 : 1, CreatedAt = DateTimeOffset.UtcNow,
                Items = [new SalesOrderItem { ProductId = 1000 + i, ProductNumber = $"P{i}", ProductName = $"کالا {i}", Quantity = i, UnitId = 1 }]
            });
        }
        // soft-deleted order must be invisible to both list and facets
        db.Orders.Add(new SalesOrder
        {
            OrderNumber = "0527499999", CustomerId = 999, CustomerName = "حذف‌شده", HeaderProductGroupId = 11,
            OrderDate = new DateOnly(2026, 12, 1), SalesTypeId = 1, OrderStatusId = 1, CreatedAt = DateTimeOffset.UtcNow,
            Items = [new SalesOrderItem { ProductId = 9, ProductNumber = "P9", ProductName = "کالا ۹", Quantity = 50, UnitId = 1 }]
        });
        await db.SaveChangesAsync();
        // mark the fixture order soft-deleted at the database (EF insert of the inherited DeletedAt is not the subject here)
        await db.Database.ExecuteSqlRawAsync("UPDATE \"SalesOrder\" SET \"DeletedAt\" = '2026-12-01 00:00:00' WHERE \"OrderNumber\" = '0527499999'");
        db.ChangeTracker.Clear();
        var store = new SalesOrderStore(db, new ConfigurationBuilder().Build());
        return (connection, db, store);
    }

    [Fact]
    public async Task List_filters_by_all_allowlisted_columns_and_preserves_leading_zero_order_numbers()
    {
        var (connection, db, store) = await CreateAsync();
        await using var _ = connection;
        await using var __ = db;

        var exact = await store.ListAsync(new SalesOrderListRequest(1, 20, SortBy: "orderNumber", Descending: false) { Filters = "orderNumber:equals:052740042" }, default);
        Assert.Equal(1, exact.TotalCount);
        Assert.Equal("052740042", Assert.Single(exact.Items).OrderNumber);

        var contains = await store.ListAsync(new SalesOrderListRequest(1, 100) { Filters = "orderNumber:contains:05274" }, default);
        Assert.Equal(105, contains.TotalCount);

        var quantity = await store.ListAsync(new SalesOrderListRequest(1, 100) { Filters = "totalQuantity:between:10|20" }, default);
        Assert.Equal(11, quantity.TotalCount);

        var date = await store.ListAsync(new SalesOrderListRequest(1, 100) { Filters = "orderDate:between:2026-11-05|2026-11-10" }, default);
        Assert.All(date.Items, x => Assert.InRange(x.OrderDate, new DateOnly(2026, 11, 5), new DateOnly(2026, 11, 10)));
        Assert.Equal(24, date.TotalCount);

        var combined = await store.ListAsync(new SalesOrderListRequest(1, 100) { Filters = "customerId:equals:101;totalQuantity:greaterOrEqual:100;statusId:equals:1" }, default);
        Assert.NotEmpty(combined.Items);
        Assert.All(combined.Items, x => { Assert.Equal(101, x.CustomerId); Assert.True(x.TotalQuantity >= 100); Assert.Equal(1, x.OrderStatusId); });

        var invalid = await Assert.ThrowsAsync<SalesValidationException>(() => store.ListAsync(new SalesOrderListRequest(1, 20) { Filters = "rawSql:equals:1" }, default));
        Assert.Contains("فیلتر نامعتبر", invalid.Message);
    }

    [Fact]
    public async Task Facets_are_distinct_server_side_paged_searchable_and_exclude_own_filter_while_applying_others()
    {
        var (connection, db, store) = await CreateAsync();
        await using var _ = connection;
        await using var __ = db;

        var all = await store.FacetsAsync(new SalesOrderFacetRequest("customer", PageSize: 2), default);
        Assert.Equal(3, all.Total);
        Assert.Equal(2, all.Items.Count);
        Assert.DoesNotContain(all.Items, x => x.Id == 999);
        var page2 = await store.FacetsAsync(new SalesOrderFacetRequest("customer", Page: 2, PageSize: 2), default);
        Assert.Single(page2.Items);

        var search = await store.FacetsAsync(new SalesOrderFacetRequest("customer", Search: "ج"), default);
        Assert.Equal(103, Assert.Single(search.Items).Id);
        Assert.Equal("شرکت ج", search.Items[0].Label);
        Assert.Equal(35, search.Items[0].Count);

        // Own customer filter is ignored, but the quantity filter still narrows the facet.
        var otherFilter = await store.FacetsAsync(new SalesOrderFacetRequest("customer", PageSize: 50) { Filters = "customerId:equals:101;totalQuantity:greaterOrEqual:100" }, default);
        Assert.Equal(3, otherFilter.Total);
        Assert.Equal([101L, 102L, 103L], otherFilter.Items.Select(x => x.Id).ToArray());

        var narrowed = await store.FacetsAsync(new SalesOrderFacetRequest("customer", PageSize: 50) { Filters = "groupId:equals:11;totalQuantity:greaterOrEqual:100" }, default);
        Assert.Equal([101L, 102L, 103L], narrowed.Items.Select(x => x.Id).ToArray());
        Assert.Equal(3, narrowed.Total);

        var groups = await store.FacetsAsync(new SalesOrderFacetRequest("group", PageSize: 50), default);
        Assert.Equal(2, groups.Total);
        Assert.Equal(53, groups.Items.Single(x => x.Id == 11).Count);

        var statuses = await store.FacetsAsync(new SalesOrderFacetRequest("status", PageSize: 50), default);
        Assert.Equal(2, statuses.Items.Count);
        Assert.Contains(statuses.Items, x => x.Id == 1 && x.Label == "ثبت شده" && x.Count == 84);
        Assert.Contains(statuses.Items, x => x.Id == 2 && x.Label == "تأیید شده" && x.Count == 21);

        var badFacet = await Assert.ThrowsAsync<SalesValidationException>(() => store.FacetsAsync(new SalesOrderFacetRequest("rawSql"), default));
        Assert.Contains("فیلتر نامعتبر", badFacet.Message);
    }
}
