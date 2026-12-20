using System.Globalization;
using System.Text;
using Erp.Application.Security;
using Erp.Contracts.Security;
using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

/// <summary>Focused collaborator for login-audit queries and CSV export.</summary>
public sealed class SecurityAuditAdmin(SecurityDbContext db)
{
    public async Task<PagedResult<LoginAuditDto>> QueryAsync(AuditQuery query, CancellationToken ct = default)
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

    public async Task<string> ExportCsvAsync(AuditQuery query, CancellationToken ct = default)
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
