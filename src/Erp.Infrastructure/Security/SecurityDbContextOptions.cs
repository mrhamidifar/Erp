using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Erp.Infrastructure.Security;

/// <summary>
/// The SQL Server and SQLite models intentionally differ, so the EF model cache key includes the
/// provider name; otherwise the first model built in a process would be reused for the other provider.
/// </summary>
public sealed class SecurityModelCacheKeyFactory : IModelCacheKeyFactory
{
    public object Create(DbContext context, bool designTime) =>
        context is SecurityDbContext security
            ? (security.GetType(), security.ProviderKey, designTime)
            : (context.GetType(), designTime);
}

public static class SecurityDbContextOptions
{
    public static DbContextOptions<SecurityDbContext> Build(Action<DbContextOptionsBuilder> configure)
    {
        ArgumentNullException.ThrowIfNull(configure);
        var builder = new DbContextOptionsBuilder<SecurityDbContext>();
        configure(builder);
        builder.ReplaceService<IModelCacheKeyFactory, SecurityModelCacheKeyFactory>();
        return builder.Options;
    }
}
