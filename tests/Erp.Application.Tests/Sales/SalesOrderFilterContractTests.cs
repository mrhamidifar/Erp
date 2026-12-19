using Erp.Application.Sales;

namespace Erp.Application.Tests;

public sealed class SalesOrderFilterContractTests
{
    [Fact]
    public void Parse_roundtrips_canonical_wire_and_normalizes_persian_digits()
    {
        var parsed = SalesOrderFilterContract.Parse(" orderNumber : contains : ۰۵۲۷۴ ; totalQuantity:between:1.5|5; orderDate:between:2026-12-01|2026-12-19; customerId:equals:۱۰۱ ");
        Assert.Equal(4, parsed.Count);
        Assert.Equal("05274", parsed[0].Value);
        Assert.Equal("orderNumber:contains:05274;totalQuantity:between:1.5|5;orderDate:between:2026-12-01|2026-12-19;customerId:equals:101", SalesOrderFilterContract.ToWire(parsed));
    }

    [Theory]
    [InlineData("unknown:equals:1")]
    [InlineData("orderNumber:greaterThan:1")]
    [InlineData("customerId:contains:1")]
    [InlineData("totalQuantity:equals:abc")]
    [InlineData("orderDate:equals:2026-13-01")]
    [InlineData("orderDate:between:2026-12-19|2026-12-01")]
    [InlineData("totalQuantity:between:5|1")]
    [InlineData("orderNumber:equals")]
    public void Parse_rejects_non_allowlisted_or_invalid_filters_with_persian_validation_error(string raw)
    {
        var error = Assert.Throws<SalesValidationException>(() => SalesOrderFilterContract.Parse(raw));
        Assert.Contains("فیلتر نامعتبر", error.Message);
    }

    [Fact]
    public void WithoutField_excludes_only_own_field_for_facets()
    {
        var filters = SalesOrderFilterContract.Parse("customerId:equals:101;groupId:equals:11;totalQuantity:greaterOrEqual:5");
        var rest = SalesOrderFilterContract.WithoutField(filters, SalesOrderFilterField.CustomerId);
        Assert.Equal(["groupId:equals:11", "totalQuantity:greaterOrEqual:5"], rest.Select(x => $"{SalesOrderFilterContract.WireName(x.Field)}:{SalesOrderFilterContract.WireName(x.Operator)}:{x.Value}"));
    }
}
