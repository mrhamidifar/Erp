using Erp.Application.Sales;
using Erp.Contracts.Sales;

namespace Erp.Api.Sales;

public sealed class SalesExceptionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try { await next(context); }
        catch (Exception e) when (e is SalesValidationException or SalesUnavailableException or SalesConflictException)
        {
            var (status, code) = e switch
            {
                SalesValidationException => (400, "sales_validation"),
                SalesConflictException => (409, "sales_conflict"),
                _ => (503, "sales_unavailable")
            };
            context.Response.StatusCode = status;
            await context.Response.WriteAsJsonAsync(new { code, message = e.Message });
        }
    }
}

public static class SalesEndpoints
{
    public static void MapSalesEndpoints(this IEndpointRouteBuilder app)
    {
        var enabled = app.ServiceProvider.GetRequiredService<IConfiguration>().GetValue("Security:Enabled", true);
        var group = app.MapGroup("/api/sales").WithTags("Sales");
        // Secure mode uses existing authenticated administrator role until sales permission catalog is approved.
        if (enabled) group.RequireAuthorization(policy => policy.RequireAuthenticatedUser().RequireRole("administrator"));
        else group.RequireAuthorization();
        group.MapGet("/customers", async (IRahkaranGateway gateway, CancellationToken ct, int state = 2) => Results.Ok(await gateway.GetCustomersAsync(state, ct)));
        group.MapGet("/product-groups", async (IRahkaranGateway gateway, CancellationToken ct, int groupingId = 576) => Results.Ok(await gateway.GetProductGroupsAsync(groupingId, ct)));
        group.MapGet("/product-groups/{groupId:long}/products", async (long groupId, IRahkaranGateway gateway, CancellationToken ct, int groupingId = 576) => Results.Ok(await gateway.GetProductsInGroupAsync(groupId, groupingId, ct)));
        group.MapGet("/units", async (IRahkaranGateway gateway, CancellationToken ct) => Results.Ok(await gateway.GetUnitsAsync(ct)));
        group.MapGet("/configuration", async (ISalesOrderStore store, CancellationToken ct) => Results.Ok(await store.GetConfigurationAsync(ct)));
        group.MapGet("/orders", async ([AsParameters] SalesOrderListRequest request, ISalesOrderStore store, CancellationToken ct) => Results.Ok(await store.ListAsync(request, ct)));
        group.MapGet("/orders/facets", async ([AsParameters] SalesOrderFacetRequest request, ISalesOrderStore store, CancellationToken ct) => Results.Ok(await store.FacetsAsync(request, ct)));
        group.MapGet("/orders/{id:int}", async (int id, SalesOrderService service, CancellationToken ct) =>
            await service.GetAsync(id, ct) is { } order ? Results.Ok(order) : Results.NotFound());
        group.MapPost("/orders", async (CreateSalesOrderRequest request, SalesOrderService service, CancellationToken ct) =>
        {
            var order = await service.CreateAsync(request, ct);
            return Results.Created($"/api/sales/orders/{order.Id}", order);
        });
        group.MapPut("/orders/{id:int}", async (int id, UpdateSalesOrderRequest request, SalesOrderService service, CancellationToken ct) =>
            await service.UpdateAsync(id, request, ct) is { } updated ? Results.Ok(updated) : Results.NotFound());
        group.MapDelete("/orders/{id:int}", async (int id, SalesOrderService service, CancellationToken ct) =>
            await service.DeleteAsync(id, ct) ? Results.NoContent() : Results.NotFound());
        // ERP-074-14: recycle bin + audit history (no schema change; generic shape over DeletedAt/audit fields).
        group.MapGet("/orders/trash", async (SalesOrderService service, CancellationToken ct) => Results.Ok(await service.GetTrashAsync(ct)));
        group.MapPost("/orders/{id:int}/restore", async (int id, SalesOrderService service, CancellationToken ct) =>
            await service.RestoreAsync(id, ct) ? Results.NoContent() : Results.NotFound());
        group.MapGet("/orders/{id:int}/history", async (int id, SalesOrderService service, CancellationToken ct) => Results.Ok(await service.GetHistoryAsync(id, ct)));
    }
}
