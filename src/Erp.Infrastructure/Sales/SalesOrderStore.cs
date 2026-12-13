using Erp.Application.Sales;
using Erp.Contracts.Sales;
using Erp.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Erp.Infrastructure.Sales;

public sealed class SalesOrderStore(SalesDbContext db, IConfiguration configuration) : ISalesOrderStore
{
    public async Task<SalesConfiguration> GetConfigurationAsync(CancellationToken cancellationToken) => new(
        await db.SalesTypes.Select(x => new SalesLookup(x.Id, x.Title)).ToListAsync(cancellationToken),
        await db.Units.Select(x => new SalesLookup(x.Id, x.Title)).ToListAsync(cancellationToken),
        await db.Statuses.Select(x => new SalesLookup(x.Id, x.Title)).ToListAsync(cancellationToken));
    public Task<bool> OrderNumberExistsAsync(string number, CancellationToken cancellationToken) => db.Orders.IgnoreQueryFilters().AnyAsync(x => x.OrderNumber == number, cancellationToken);
    public async Task AddAsync(SalesOrder order, CancellationToken cancellationToken)
    {
        // Bypass actor is approved, but its security.User row must already exist. Never seed security here.
        if (!configuration.GetValue("Security:Enabled", true) && !await db.Set<SalesAuditUser>().AnyAsync(x => x.Id == 1, cancellationToken))
            throw new SalesUnavailableException("Development audit actor security.User Id=1 does not exist. Architect must provision/approve audit actor.");
        db.Orders.Add(order);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException e) when (e.InnerException is Microsoft.Data.SqlClient.SqlException { Number: 2601 or 2627 })
        { throw new SalesConflictException("شماره سفارش یا شناسه پیش‌فاکتور تکراری است."); }
    }
    public Task<SalesOrder?> GetAsync(int id, CancellationToken cancellationToken) => db.Orders.AsNoTracking().Include(x => x.Items).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
}

public static class SalesRegistration
{
    public static IServiceCollection AddSales(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddMemoryCache();
        services.AddHttpContextAccessor();
        services.AddScoped<Erp.Infrastructure.Security.SecurityAuditInterceptor>();
        services.AddDbContext<SalesDbContext>(options =>
        {
            var connection = configuration.GetConnectionString("Erp");
            if (string.IsNullOrWhiteSpace(connection)) throw new SalesUnavailableException("ConnectionStrings:Erp is missing.");
            options.UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "sales"));
        });
        services.AddScoped<ISalesOrderStore, SalesOrderStore>();
        services.AddScoped<SalesOrderService>();
        services.AddSingleton<IRahkaranEndpointContract, RahkaranEndpointContract>();
        services.AddHttpClient<IRahkaranGateway, RahkaranHttpGateway>().ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler { AllowAutoRedirect = false });
        return services;
    }
}
