using Erp.Application.Ui;
using Erp.Infrastructure.Security;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Erp.Infrastructure.Common.Auditing;
namespace Erp.Infrastructure.Ui;

public static class UiPreferencesRegistration
{
    public static IServiceCollection AddUiPreferences(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddScoped<SecurityAuditInterceptor>();
        services.AddDbContext<UiPreferencesDbContext>(options =>
        {
            var connection = configuration.GetConnectionString("Erp");
            if (string.IsNullOrWhiteSpace(connection))
                throw new InvalidOperationException("ConnectionStrings:Erp is missing.");
            options.UseSqlServer(connection, sql => sql.MigrationsHistoryTable("__EFMigrationsHistory", "ui"));
        });
        services.AddScoped<IUiPreferencesStore, UiPreferencesStore>();
        return services;
    }
}
