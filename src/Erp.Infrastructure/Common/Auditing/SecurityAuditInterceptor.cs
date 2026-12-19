using System.Security.Claims;
using Erp.Domain.Common.Auditing;
using Erp.Domain.Security;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Erp.Infrastructure.Common.Auditing;

public sealed class SecurityAuditInterceptor(IHttpContextAccessor? http = null, TimeProvider? clock = null) : SaveChangesInterceptor
{
    public int? CurrentUserId => int.TryParse(http?.HttpContext?.User.FindFirstValue("sub"), out var id) && id > 0 ? id : null;

    private void Apply(DbContext? context)
    {
        if (context is null) return;
        context.ChangeTracker.DetectChanges();
        var now = (clock ?? TimeProvider.System).GetUtcNow();
        foreach (var entry in context.ChangeTracker.Entries<IAuditedEntity>())
        {
            if (entry.Entity is LoginAudit && entry.State is EntityState.Modified or EntityState.Deleted)
                throw new InvalidOperationException("Login audit evidence is append-only.");
            switch (entry.State)
            {
                case EntityState.Added:
                    entry.Entity.CreatedAt = now;
                    entry.Entity.CreatedBy = CurrentUserId;
                    entry.Entity.ModifiedAt = null;
                    entry.Entity.ModifiedBy = null;
                    entry.Entity.DeletedAt = null;
                    entry.Entity.DeletedBy = null;
                    break;
                case EntityState.Modified:
                case EntityState.Deleted:
                    var deleted = entry.State == EntityState.Deleted;
                    entry.State = EntityState.Modified;
                    entry.Property(x => x.CreatedAt).IsModified = false;
                    entry.Property(x => x.CreatedBy).IsModified = false;
                    entry.Entity.ModifiedAt = now;
                    entry.Entity.ModifiedBy = CurrentUserId;
                    if (deleted)
                    {
                        entry.Entity.DeletedAt = now;
                        entry.Entity.DeletedBy = CurrentUserId;
                    }
                    break;
            }
        }
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Apply(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Apply(eventData.Context);
        return ValueTask.FromResult(result);
    }
}
