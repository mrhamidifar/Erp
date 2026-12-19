using System.Globalization;
using System.Text;
using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

public sealed partial class SecurityAdminService
{
    public async Task<IReadOnlyList<SecuritySettingDto>> ListSettingsAsync(CancellationToken ct = default)
    {
        var all = await db.Settings.AsNoTracking().OrderBy(x => x.Key).ToListAsync(ct);
        return all.Select(x => new SecuritySettingDto(x.Key, x.Value, x.Title)).ToList();
    }

    public async Task<SecuritySettingDto> UpdateSettingAsync(string key, UpdateSecuritySettingRequest request, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(request);
        var setting = await db.Settings.AsNoTracking().SingleOrDefaultAsync(x => x.Key == key, ct) ?? throw new KeyNotFoundException("Security setting not found.");
        await settings.SetAsync(key, request.Value ?? "", ct);
        return new SecuritySettingDto(setting.Key, request.Value ?? "", setting.Title);
    }

    public async Task<PagedResult<LoginAuditDto>> QueryAuditsAsync(AuditQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var page = Math.Max(1, query.Page);
        var pageSize = Math.Clamp(query.PageSize, 1, 200);
        var filtered = FilterAudits(query);
        var total = await filtered.CountAsync(ct);
        var items = await filtered.OrderByDescending(x => x.At).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(x => new LoginAuditDto(x.Id, x.UserName, x.UserId, x.Succeeded, x.Reason, x.Ip, x.UserAgent, x.At))
            .ToListAsync(ct);
        return new PagedResult<LoginAuditDto>(items, page, pageSize, total);
    }

    public async Task<string> ExportAuditsCsvAsync(AuditQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        var rows = await FilterAudits(query).OrderByDescending(x => x.At).Take(10_000)
            .Select(x => new LoginAuditDto(x.Id, x.UserName, x.UserId, x.Succeeded, x.Reason, x.Ip, x.UserAgent, x.At))
            .ToListAsync(ct);
        var csv = new StringBuilder("\uFEFF");
        csv.AppendLine("At,UserName,UserId,Succeeded,Reason,Ip,UserAgent");
        foreach (var row in rows)
        {
            csv.Append(Csv(row.At.ToString("O", CultureInfo.InvariantCulture))).Append(',')
                .Append(Csv(row.UserName)).Append(',')
                .Append(Csv(row.UserId?.ToString())).Append(',')
                .Append(row.Succeeded ? "true" : "false").Append(',')
                .Append(Csv(row.Reason)).Append(',')
                .Append(Csv(row.Ip)).Append(',')
                .Append(Csv(row.UserAgent)).AppendLine();
        }

        return csv.ToString();
    }

    private IQueryable<LoginAudit> FilterAudits(AuditQuery query)
    {
        var filtered = db.LoginAudits.AsNoTracking();
        if (query.From is { } from)
        {
            filtered = filtered.Where(x => x.At >= from);
        }

        if (query.To is { } to)
        {
            filtered = filtered.Where(x => x.At <= to);
        }

        if (!string.IsNullOrWhiteSpace(query.UserName))
        {
            var term = query.UserName.Trim();
            filtered = filtered.Where(x => x.UserName.Contains(term));
        }

        if (query.Succeeded is { } succeeded)
        {
            filtered = filtered.Where(x => x.Succeeded == succeeded);
        }

        return filtered;
    }

    private static string Csv(string? value) => value is null ? "" : "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
}
