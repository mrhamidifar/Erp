using Erp.Application.Sales;
using Erp.Contracts.Sales;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Configuration;

namespace Erp.Infrastructure.Sales;

// Implement ONLY after architect supplies endpoint paths and a captured/Swagger wire schema.
public interface IRahkaranEndpointContract
{
    HttpRequestMessage Customers(int state);
    HttpRequestMessage ProductGroups(int groupingId);
    HttpRequestMessage Products(long groupId, int groupingId);
    Task<IReadOnlyList<SalesLookup>> ReadAsync(HttpResponseMessage response, CancellationToken cancellationToken);
}

public sealed class RahkaranHttpGateway(HttpClient http, IMemoryCache cache, IConfiguration configuration, IRahkaranEndpointContract? contract = null) : IRahkaranGateway
{
    public Task<IReadOnlyList<SalesLookup>> GetCustomersAsync(int state, CancellationToken cancellationToken = default) =>
        FetchAsync($"customers:{state}", () => contract!.Customers(state), cancellationToken);
    public Task<IReadOnlyList<SalesLookup>> GetProductGroupsAsync(int groupingId = 576, CancellationToken cancellationToken = default) =>
        FetchAsync($"groups:{groupingId}", () => contract!.ProductGroups(groupingId), cancellationToken);
    public Task<IReadOnlyList<SalesLookup>> GetProductsInGroupAsync(long groupId, int groupingId = 576, CancellationToken cancellationToken = default) =>
        FetchAsync($"products:{groupingId}:{groupId}", () => contract!.Products(groupId, groupingId), cancellationToken);

    private async Task<IReadOnlyList<SalesLookup>> FetchAsync(string key, Func<HttpRequestMessage> requestFactory, CancellationToken cancellationToken)
    {
        if (contract is null) throw new SalesUnavailableException("Rahkaran endpoint/JSON contract is not approved or configured.");
        var apiKey = configuration["Rahkaran:ApiKey"];
        if (string.IsNullOrWhiteSpace(apiKey)) throw new SalesUnavailableException("Rahkaran:ApiKey is missing.");
        var baseUrl = configuration["Rahkaran:BaseUrl"] ?? "http://192.168.11.82/sgwebapi";
        if (!Uri.TryCreate(baseUrl.TrimEnd('/') + "/", UriKind.Absolute, out var baseUri) || baseUri.Scheme is not ("http" or "https"))
            throw new SalesUnavailableException("Rahkaran:BaseUrl is invalid.");
        var cacheKey = $"rahkaran:{baseUri}:{key}";
        if (cache.TryGetValue<IReadOnlyList<SalesLookup>>(cacheKey, out var cached)) return cached!;
        using var request = requestFactory();
        if (request.RequestUri is null || request.RequestUri.IsAbsoluteUri)
            throw new SalesUnavailableException("Rahkaran contract must use relative paths.");
        request.RequestUri = new Uri(baseUri, request.RequestUri);
        if (request.RequestUri.Authority != baseUri.Authority) throw new SalesUnavailableException("Invalid Rahkaran endpoint authority.");
        request.Headers.Add("X-Api-Key", apiKey);
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Rahkaran:TimeoutSeconds", 15), 1, 60)));
        try
        {
            using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (!response.IsSuccessStatusCode) throw new SalesUnavailableException("Rahkaran lookup request failed.");
            try
            {
                var rows = await contract.ReadAsync(response, timeout.Token);
                cache.Set(cacheKey, rows, TimeSpan.FromSeconds(Math.Clamp(configuration.GetValue("Rahkaran:LookupCacheTtlSeconds", 300), 1, 3600)));
                return rows;
            }
            catch (Exception e) when (e is System.Text.Json.JsonException or KeyNotFoundException or InvalidOperationException or FormatException)
            { throw new SalesUnavailableException("Rahkaran response does not match the verified lookup contract."); }
        }
        catch (HttpRequestException) { throw new SalesUnavailableException("Rahkaran is unavailable."); }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested) { throw new SalesUnavailableException("Rahkaran request timed out."); }
    }
}
