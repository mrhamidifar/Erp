using Erp.Domain.Sales;
using Erp.Infrastructure.Sales;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Tests;

public sealed class SalesItemFieldsPersistenceTests
{
    [Fact]
    public async Task Item_ship_date_and_priority_persist_and_read_back_per_row()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var db = new SalesDbContext(new DbContextOptionsBuilder<SalesDbContext>().UseSqlite(connection).Options);
        await using (var cmd = connection.CreateCommand())
        {
            cmd.CommandText = "CREATE TABLE \"User\" (\"Id\" INTEGER NOT NULL PRIMARY KEY);\n" + db.Database.GenerateCreateScript();
            await cmd.ExecuteNonQueryAsync();
        }
        if (!await db.Statuses.AnyAsync()) db.Statuses.Add(new OrderStatus { Id = 1, Code = "registered", Title = "ثبت شده" });
        if (!await db.SalesTypes.AnyAsync()) db.SalesTypes.Add(new SalesType { Id = 1, Code = "01", Title = "فروش" });
        if (!await db.Units.AnyAsync()) db.Units.Add(new Unit { Id = 1, Code = "1", Title = "عدد" });
        await db.SaveChangesAsync();

        var order = new SalesOrder
        {
            OrderNumber = "052680001", CustomerId = 12, CustomerName = "مشتری", HeaderProductGroupId = 8,
            OrderDate = new DateOnly(2026, 12, 13), SalesTypeId = 1, OrderStatusId = 1, CreatedAt = DateTimeOffset.UtcNow,
            Items =
            [
                new SalesOrderItem
                {
                    ProductId = 41, ProductNumber = "P41", ProductName = "کالا ۱", Quantity = 2, UnitId = 1, ItemNumber = "05268000101",
                    SalesRequestedShipByDate = new DateOnly(2026, 7, 8), IsPriority = true
                },
                new SalesOrderItem
                {
                    ProductId = 42, ProductNumber = "P42", ProductName = "کالا ۲", Quantity = 3, UnitId = 1, ItemNumber = "05268000102",
                    SalesRequestedShipByDate = null, IsPriority = false
                }
            ]
        };
        db.Orders.Add(order);
        await db.SaveChangesAsync();
        var orderId = order.Id;
        db.ChangeTracker.Clear();

        var store = new SalesOrderStore(db, new ConfigurationBuilder().Build());
        var read = await store.GetAsync(orderId, default);
        Assert.NotNull(read);
        var first = read!.Items.Single(x => x.ItemNumber == "05268000101");
        var second = read.Items.Single(x => x.ItemNumber == "05268000102");
        Assert.Equal(new DateOnly(2026, 7, 8), first.SalesRequestedShipByDate);
        Assert.True(first.IsPriority);
        Assert.Null(second.SalesRequestedShipByDate);
        Assert.False(second.IsPriority);

        // Round-trip update: clear one row, set the other; reload from the database.
        var tracked = await store.GetTrackedAsync(orderId, default);
        Assert.NotNull(tracked);
        var storedFirst = tracked!.Items.Single(x => x.ItemNumber == "05268000101");
        storedFirst.SalesRequestedShipByDate = null;
        storedFirst.IsPriority = false;
        var storedSecond = tracked.Items.Single(x => x.ItemNumber == "05268000102");
        storedSecond.SalesRequestedShipByDate = new DateOnly(2027, 2, 3);
        storedSecond.IsPriority = true;
        await store.UpdateAsync(tracked, default);
        db.ChangeTracker.Clear();

        var reread = await store.GetAsync(orderId, default);
        var againFirst = reread!.Items.Single(x => x.ItemNumber == "05268000101");
        var againSecond = reread.Items.Single(x => x.ItemNumber == "05268000102");
        Assert.Null(againFirst.SalesRequestedShipByDate);
        Assert.False(againFirst.IsPriority);
        Assert.Equal(new DateOnly(2027, 2, 3), againSecond.SalesRequestedShipByDate);
        Assert.True(againSecond.IsPriority);
    }
}
