using Erp.App.Web.Security;
using Erp.Contracts.Sales;

namespace Erp.App.Web.Sales;
public sealed class BffSalesApi(BffApiClient api) : ISalesApi
{
    public async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        var result = await api.GetAsync<T>(path, cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("دریافت اطلاعات", result.StatusCode, result.ErrorCode);
        return result.Value;
    }
    public Task<SalesOrderResponse> GetOrderAsync(int id, CancellationToken cancellationToken = default) =>
        GetAsync<SalesOrderResponse>(SalesApiRoutes.Order(id), cancellationToken);
    public Task<SalesOrderPage> GetOrdersAsync(SalesOrderListRequest request, CancellationToken cancellationToken = default) =>
        GetAsync<SalesOrderPage>(SalesApiRoutes.Orders(request), cancellationToken);
    public Task<SalesOrderFacetPage> GetFacetsAsync(SalesOrderFacetRequest request, CancellationToken cancellationToken = default) =>
        GetAsync<SalesOrderFacetPage>(SalesApiRoutes.Facets(request), cancellationToken);
    public Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SalesLookup>>(SalesApiRoutes.Customers(), cancellationToken);
    public Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = SalesApiRoutes.DefaultGroupingId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SalesLookup>>(SalesApiRoutes.ProductGroups(groupingId), cancellationToken);
    public Task<IReadOnlyList<SalesProductLookup>> GetProductsInGroupAsync(long groupId, int groupingId = SalesApiRoutes.DefaultGroupingId, CancellationToken cancellationToken = default) =>
        GetAsync<IReadOnlyList<SalesProductLookup>>(SalesApiRoutes.ProductsInGroup(groupId, groupingId), cancellationToken);
    public Task<SalesConfiguration> GetConfigurationAsync(CancellationToken cancellationToken = default) =>
        GetAsync<SalesConfiguration>(SalesApiRoutes.Configuration, cancellationToken);

    public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync<SalesOrderResponse>(HttpMethod.Post, "/api/sales/orders", request, cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("ثبت سفارش", result.StatusCode, result.ErrorCode);
        return result.Value;
    }
    public async Task<SalesOrderResponse> UpdateAsync(int id, UpdateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync<SalesOrderResponse>(HttpMethod.Put, $"/api/sales/orders/{id}", request, cancellationToken);
        if (!result.Success || result.Value is null) throw Failure("به‌روزرسانی سفارش", result.StatusCode, result.ErrorCode);
        return result.Value;
    }
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        var result = await api.SendAsync(HttpMethod.Delete, $"/api/sales/orders/{id}", null, cancellationToken);
        if (!result.Success) throw Failure("حذف سفارش", result.StatusCode, result.ErrorCode);
    }
    public async Task<IReadOnlyList<SalesTrashRow>> GetTrashAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<IReadOnlyList<SalesTrashRow>>("/api/sales/orders/trash", cancellationToken);
    public async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        var result = await api.SendAsync(HttpMethod.Post, $"/api/sales/orders/{id}/restore", null, cancellationToken);
        if (!result.Success) throw Failure("بازیابی سفارش", result.StatusCode, result.ErrorCode);
    }
    public async Task<IReadOnlyList<SalesHistoryRow>> GetHistoryAsync(int id, CancellationToken cancellationToken = default) =>
        await GetAsync<IReadOnlyList<SalesHistoryRow>>($"/api/sales/orders/{id}/history", cancellationToken);

    /// <summary>پیام خطای کاربر همیشه فارسی است؛ کد فنی/متن انگلیسی سرور به کاربر نمایش داده نمی‌شود.</summary>
    private static InvalidOperationException Failure(string action, int statusCode, string? errorCode)
    {
        var reason = errorCode switch
        {
            "sales_validation" => "اطلاعات ارسال‌شده معتبر نیست.",
            "sales_conflict" => "تداخل در ذخیره‌سازی رخ داد؛ لطفاً دوباره تلاش کنید.",
            "sales_unavailable" => "سرویس فروش یا راهکاران در دسترس نیست.",
            "unauthorized" => "احراز هویت لازم است.",
            "forbidden" => "دسترسی لازم وجود ندارد.",
            _ => statusCode switch
            {
                400 => "اطلاعات درخواست معتبر نیست.",
                401 => "احراز هویت لازم است.",
                403 => "دسترسی لازم وجود ندارد.",
                404 => "مورد درخواستی یافت نشد.",
                >= 500 => "خطای سرور؛ لطفاً دوباره تلاش کنید.",
                _ => "انجام درخواست ناموفق بود."
            }
        };
        return new InvalidOperationException($"{action} انجام نشد: {reason}");
    }
}
