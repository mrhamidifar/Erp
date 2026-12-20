using Erp.Domain.Sales;
using Erp.Infrastructure.Sales;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Tests;

public sealed class SalesModelTests
{
    [Fact]
    public void Model_has_independent_sales_schema_and_unique_identifiers()
    {
        using var db = new SalesDbContext(new DbContextOptionsBuilder<SalesDbContext>().UseSqlServer("Server=localhost;Database=model;Integrated Security=true").Options);
        var order = db.Model.FindEntityType(typeof(SalesOrder))!;
        Assert.Equal("sales", order.GetSchema());
        Assert.Contains(order.GetIndexes(), x => x.IsUnique && x.Properties.Single().Name == "OrderNumber");
        Assert.Contains(order.GetIndexes(), x => x.IsUnique && x.Properties.Single().Name == "RahkaranProformaId" && x.GetFilter() == "[RahkaranProformaId] IS NOT NULL");
        Assert.Equal(3, order.GetForeignKeys().Count(x => x.PrincipalEntityType.GetTableName() == "User"));
        var item = db.Model.FindEntityType(typeof(SalesOrderItem))!;
        Assert.Contains(item.GetIndexes(), x => x.IsUnique && x.Properties.Single().Name == "ItemNumber");
        var ship = item.FindProperty(nameof(SalesOrderItem.SalesRequestedShipByDate))!;
        Assert.True(ship.IsNullable);
        Assert.Equal(typeof(DateOnly?), ship.ClrType);
        Assert.Equal("date", ship.GetColumnType());
        var priority = item.FindProperty(nameof(SalesOrderItem.IsPriority))!;
        Assert.False(priority.IsNullable);
        Assert.Equal(typeof(bool), priority.ClrType);
        Assert.Equal(false, priority.GetDefaultValue());
        Assert.Equal("bit", priority.GetColumnType());
        var counter = db.Model.FindEntityType(typeof(SalesOrderYearCounter))!;
        Assert.Contains(counter.GetIndexes(), x => x.IsUnique && x.Properties.Single().Name == "PersianYear");
        Assert.Equal(3, counter.GetForeignKeys().Count());
    }
}
