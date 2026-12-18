namespace Erp.Infrastructure.Sales.Configurations;

/// <summary>Deterministic seed timestamp; keep unchanged so the model snapshot stays identical.</summary>
internal static class SalesSeeds
{
    public static readonly DateTimeOffset Epoch = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);
}