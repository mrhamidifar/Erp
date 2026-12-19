using Erp.Contracts.Security;

namespace Erp.UI.Shared.Tests;

public sealed class SecurityApiRoutesTests
{
    [Fact]
    public void Users_route_keeps_first_page_empty_search_canonical_and_encodes_search()
    {
        Assert.Equal("/api/security/users", SecurityApiRoutes.Users("", 1, 25));
        Assert.Equal("/api/security/users?page=2&pageSize=25&search=%D9%85%DB%8C%D8%B1", SecurityApiRoutes.Users("میر", 2, 25));
        Assert.Equal("/api/security/users?page=1&pageSize=25&search=a%20b", SecurityApiRoutes.Users("a b", 1, 25));
    }

    [Fact]
    public void Audit_routes_serialize_filters_and_paging_and_export_omits_paging()
    {
        var query = new AuditQuery(new DateTimeOffset(2026, 12, 1, 8, 30, 0, TimeSpan.Zero), null, "admin", true, 3, 25);
        Assert.Equal("/api/security/audit?userName=admin&succeeded=true&from=2026-12-01T08%3A30%3A00.0000000%2B00%3A00&page=3&pageSize=25", SecurityApiRoutes.Audit(query, includePaging: true));
        Assert.Equal("/api/security/audit/export?userName=admin&succeeded=true&from=2026-12-01T08%3A30%3A00.0000000%2B00%3A00", SecurityApiRoutes.Audit(query, includePaging: false));
    }
}
