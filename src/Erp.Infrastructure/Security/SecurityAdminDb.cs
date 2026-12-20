using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>
/// Owns the single database transaction boundary for security-admin mutations.
/// Collaborators must not start their own transaction while this scope is active.
/// </summary>
internal static class SecurityAdminDb
{
    public static async Task<T> InTransactionAsync<T>(
        SecurityDbContext db,
        Func<CancellationToken, Task<T>> operation,
        CancellationToken ct)
    {
        if (db.Database.CurrentTransaction is not null)
        {
            throw new InvalidOperationException("Security admin mutation requires an owned transaction.");
        }

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var result = await operation(ct);
            await transaction.CommitAsync(ct);
            return result;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            throw;
        }
    }

    public static Task InTransactionAsync(
        SecurityDbContext db,
        Func<CancellationToken, Task> operation,
        CancellationToken ct) =>
        InTransactionAsync(db, async token =>
        {
            await operation(token);
            return true;
        }, ct);
}
