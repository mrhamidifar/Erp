using System.Text.Json;
using Erp.Contracts.Sales;

namespace Erp.Application.Tests;

public sealed class SalesItemFieldsContractTests
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public void Legacy_json_without_new_fields_defaults_to_null_and_false()
    {
        var request = JsonSerializer.Deserialize<SalesOrderItemRequest>(
            """{"productId":41,"quantity":2.5,"unitId":1,"notes":"یادداشت"}""", WebJson)!;
        Assert.Equal(41, request.ProductId);
        Assert.Null(request.ItemId);
        Assert.Null(request.SalesRequestedShipByDate);
        Assert.False(request.IsPriority);

        var response = JsonSerializer.Deserialize<SalesOrderItemResponse>(
            """{"id":9,"productId":41,"quantity":2.5,"unitId":1,"notes":"یادداشت"}""", WebJson)!;
        Assert.Null(response.ItemNumber);
        Assert.Null(response.SalesRequestedShipByDate);
        Assert.False(response.IsPriority);
    }

    [Fact]
    public void DateOnly_field_serializes_as_a_date_without_timezone_and_roundtrips()
    {
        var request = new SalesOrderItemRequest(41, 2, 1, null, ItemId: 3,
            SalesRequestedShipByDate: new DateOnly(2026, 1, 2), IsPriority: true);
        var json = JsonSerializer.Serialize(request, WebJson);
        Assert.Contains("\"salesRequestedShipByDate\":\"2026-01-02\"", json, StringComparison.Ordinal);
        Assert.DoesNotContain("T", json, StringComparison.Ordinal);
        Assert.DoesNotContain("Z", json, StringComparison.Ordinal);
        var back = JsonSerializer.Deserialize<SalesOrderItemRequest>(json, WebJson)!;
        Assert.Equal(new DateOnly(2026, 1, 2), back.SalesRequestedShipByDate);
        Assert.True(back.IsPriority);
        Assert.Equal(3, back.ItemId);

        var response = new SalesOrderItemResponse(9, 41, 2, 1, null, "05268000101",
            new DateOnly(2025, 12, 31), true);
        var responseJson = JsonSerializer.Serialize(response, WebJson);
        Assert.Contains("\"salesRequestedShipByDate\":\"2025-12-31\"", responseJson, StringComparison.Ordinal);
        Assert.DoesNotContain("T", responseJson, StringComparison.Ordinal);
        var responseBack = JsonSerializer.Deserialize<SalesOrderItemResponse>(responseJson, WebJson)!;
        Assert.Equal(new DateOnly(2025, 12, 31), responseBack.SalesRequestedShipByDate);
        Assert.True(responseBack.IsPriority);
    }
}
