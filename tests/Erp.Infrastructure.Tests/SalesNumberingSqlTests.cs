using Erp.Application.Sales;
using Erp.Domain.Sales;
using Erp.Infrastructure.Sales;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Tests;

public sealed class SalesNumberingSqlTests
{
    [LocalSqlFact]
    public async Task Isolated_SQL_database_serializes_allocations_and_rolls_back_failed_orders()
    {
        var connection = Environment.GetEnvironmentVariable("ERP_NUMBERING_TEST_CONNECTION");
        if (string.IsNullOrWhiteSpace(connection))
        {
            return;
        }
        var builder = new SqlConnectionStringBuilder(connection);
        Assert.Contains(builder.DataSource, new[] { "localhost,1433", "127.0.0.1,1433" });
        var name = "ERP_Numbering_Test_" + Guid.NewGuid().ToString("N");
        builder.InitialCatalog = "master";
        await using var master = new SqlConnection(builder.ConnectionString);
        await master.OpenAsync();
        await new SqlCommand($"CREATE DATABASE [{name}]", master).ExecuteNonQueryAsync();
        builder.InitialCatalog = name;
        var options = new DbContextOptionsBuilder<SalesDbContext>().UseSqlServer(builder.ConnectionString,
            sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "sales")).Options;
        SalesDbContext Context() => new(options);
        var config = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?> { ["Sales:NumberingTimeZoneId"] = "UTC" }).Build();
        SalesOrder Order(int unit = 1) => new() { CustomerId = 12, HeaderProductGroupId = 8, OrderDate = new(2000, 1, 1), SalesTypeId = 1, OrderStatusId = 1, Items = [SalesOrderItem.Create(41, 1, unit, null)] };
        try
        {
            await using (var setup = Context())
            {
                // Disposable fixture only, NOT an application migration/security schema change.
                await setup.Database.ExecuteSqlRawAsync("CREATE SCHEMA security");
                await setup.Database.ExecuteSqlRawAsync("CREATE TABLE security.[User] (Id int NOT NULL PRIMARY KEY)");
                await setup.Database.MigrateAsync();
            }
            var tasks = Enumerable.Range(0, 24).Select(async _ =>
            {
                await using var db = Context();
                var order = Order();
                await new SalesOrderStore(db, config, new Clock()).AddAsync(order, default);
                return order;
            });
            var orders = await Task.WhenAll(tasks);
            Assert.Equal(24, orders.Select(x => x.OrderNumber).Distinct().Count());
            Assert.All(orders, x => Assert.Matches("^05268[0-9]{4}$", x.OrderNumber));
            Assert.Equal("052680001", orders.Select(x => x.OrderNumber).Order().First());
            Assert.All(orders, x => Assert.Equal(x.OrderNumber + "01", x.Items.Single().ItemNumber));
            await using (var db = Context())
            {
                Assert.Equal(24, (await db.YearCounters.SingleAsync()).LastValue);
                var store = new SalesOrderStore(db, config);
                var page = await store.ListAsync(new(Page: 2, PageSize: 5, CustomerId: 12, HeaderProductGroupId: 8, SortBy: "orderDate", Descending: false), default);
                Assert.Equal(24, page.TotalCount);
                Assert.Equal(orders.Select(x => x.Id).Order().Skip(5).Take(5), page.Items.Select(x => x.Id));
                Assert.Empty((await store.ListAsync(new(CustomerId: 999), default)).Items);
                await Assert.ThrowsAsync<SalesValidationException>(() => store.ListAsync(new(SortBy: "DROP TABLE"), default));
                var read = await new SalesOrderStore(db, config).GetAsync(orders[0].Id, default);
                Assert.Equal(8, read!.HeaderProductGroupId);
                Assert.Equal(orders[0].Items[0].ItemNumber, read.Items[0].ItemNumber);
            }
            await using (var db = Context())
                await Assert.ThrowsAsync<DbUpdateException>(() => new SalesOrderStore(db, config, new Clock()).AddAsync(Order(999), default));
            await using (var db = Context())
            {
                Assert.Equal(24, (await db.YearCounters.SingleAsync()).LastValue);
                var counter = await db.YearCounters.SingleAsync();
                counter.LastValue = 9999;
                await db.SaveChangesAsync();
            }
            await using (var db = Context())
                await Assert.ThrowsAsync<SalesConflictException>(() => new SalesOrderStore(db, config, new Clock()).AddAsync(Order(), default));
            await using (var db = Context())
            {
                Assert.Equal(24, await db.Orders.CountAsync());
                Assert.Equal(9999, (await db.YearCounters.SingleAsync()).LastValue);
            }
            await using (var db = Context())
            {
                var nextYear = Order();
                await new SalesOrderStore(db, config, new Clock(new(2027, 3, 21, 12, 0, 0, TimeSpan.Zero))).AddAsync(nextYear, default);
                Assert.EndsWith("0001", nextYear.OrderNumber);
                Assert.Equal(2, await db.YearCounters.CountAsync());
                Assert.Equal(1, (await db.YearCounters.SingleAsync(x => x.PersianYear == 1406)).LastValue);
            }
            // ERP067: omitted configuration defaults to Tehran, crossing midnight at 20:30 UTC.
            var missingConfig = new ConfigurationBuilder().Build();
            Assert.Null(missingConfig["Sales:NumberingTimeZoneId"]);
            foreach (var (instant, expected) in new[]
            {
                (new DateTimeOffset(2027, 3, 21, 20, 29, 59, TimeSpan.Zero), "060010002"),
                (new DateTimeOffset(2027, 3, 21, 20, 30, 0, TimeSpan.Zero), "060020003")
            })
            {
                await using var db = Context();
                var order = Order();
                await new SalesOrderStore(db, missingConfig, new Clock(instant)).AddAsync(order, default);
                Assert.Equal(expected, order.OrderNumber);
                Assert.Equal(expected + "01", order.Items[0].ItemNumber);
                Assert.Equal(TimeSpan.Zero, order.CreatedAt.Offset);
            }
            await using (var db = Context())
            {
                var invalidConfig = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
                    { ["Sales:NumberingTimeZoneId"] = "Invalid/NotAZone" }).Build();
                var error = await Assert.ThrowsAsync<SalesUnavailableException>(() => new SalesOrderStore(db, invalidConfig, new Clock()).AddAsync(Order(), default));
                Assert.Equal("Sales:NumberingTimeZoneId is invalid.", error.Message);
            }
        }
        finally
        {
            SqlConnection.ClearAllPools();
            await new SqlCommand($"ALTER DATABASE [{name}] SET SINGLE_USER WITH ROLLBACK IMMEDIATE; DROP DATABASE [{name}]", master).ExecuteNonQueryAsync();
        }
    }

    private sealed class Clock(DateTimeOffset? instant = null) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => instant ?? new(2026, 12, 13, 12, 0, 0, TimeSpan.Zero);
    }
}
