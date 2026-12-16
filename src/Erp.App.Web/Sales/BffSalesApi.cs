using Erp.App.Web.Security;
using Erp.Contracts.Sales;

namespace Erp.App.Web.Sales;
public sealed class BffSalesApi(BffApiClient api) : ISalesApi
{
    public async Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default)
    {
        var result = await api.GetAsync<T>(path, cancellationToken);
        if (!result.Success || result.Value is null) throw new InvalidOperationException($"دریافت اطلاعات انجام نشد ({result.StatusCode} / {result.ErrorCode}). {result.ErrorMessage}");
        return result.Value;
    }
    public async Task<SalesOrderResponse> CreateAsync(CreateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync<SalesOrderResponse>(HttpMethod.Post, "/api/sales/orders", request, cancellationToken);
        if (!result.Success || result.Value is null) throw new InvalidOperationException($"ثبت سفارش انجام نشد ({result.StatusCode} / {result.ErrorCode}). {result.ErrorMessage}");
        return result.Value;
    }
    public async Task<SalesOrderResponse> UpdateAsync(int id, UpdateSalesOrderRequest request, CancellationToken cancellationToken = default)
    {
        var result = await api.SendAsync<SalesOrderResponse>(HttpMethod.Put, $"/api/sales/orders/{id}", request, cancellationToken);
        if (!result.Success || result.Value is null) throw new InvalidOperationException($"به‌روزرسانی سفارش انجام نشد ({result.StatusCode} / {result.ErrorCode}). {result.ErrorMessage}");
        return result.Value;
    }
    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        var result = await api.SendAsync(HttpMethod.Delete, $"/api/sales/orders/{id}", null, cancellationToken);
        if (!result.Success) throw new InvalidOperationException($"حذف سفارش انجام نشد ({result.StatusCode} / {result.ErrorCode}). {result.ErrorMessage}");
    }
    public async Task<IReadOnlyList<SalesTrashRow>> GetTrashAsync(CancellationToken cancellationToken = default) =>
        await GetAsync<IReadOnlyList<SalesTrashRow>>("/api/sales/orders/trash", cancellationToken);
    public async Task RestoreAsync(int id, CancellationToken cancellationToken = default)
    {
        if (id <= 0) throw new ArgumentOutOfRangeException(nameof(id));
        var result = await api.SendAsync(HttpMethod.Post, $"/api/sales/orders/{id}/restore", null, cancellationToken);
        if (!result.Success) throw new InvalidOperationException($"بازیابی سفارش انجام نشد ({result.StatusCode} / {result.ErrorCode}). {result.ErrorMessage}");
    }
    public async Task<IReadOnlyList<SalesHistoryRow>> GetHistoryAsync(int id, CancellationToken cancellationToken = default) =>
        await GetAsync<IReadOnlyList<SalesHistoryRow>>($"/api/sales/orders/{id}/history", cancellationToken);
}
