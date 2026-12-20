using Erp.Application.Security;
using Erp.Contracts.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>Focused collaborator for security settings.</summary>
public sealed class SecuritySettingsAdmin(SecurityDbContext db, ISecuritySettings settings)
{
    public async Task<IReadOnlyList<SecuritySettingDto>> ListAsync(CancellationToken ct = default)
    {
        var all = await db.Settings.AsNoTracking().OrderBy(x => x.Key).ToListAsync(ct);
        return all.Select(x => new SecuritySettingDto(x.Key, x.Value, x.Title)).ToList();
    }

    public async Task<SecuritySettingDto> UpdateAsync(string key, UpdateSecuritySettingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var setting = await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Key == key, ct) ?? throw new KeyNotFoundException("Security setting not found.");
        await settings.SetAsync(key, request.Value ?? "", ct);
        return new SecuritySettingDto(setting.Key, request.Value ?? "", setting.Title);
    }
}
