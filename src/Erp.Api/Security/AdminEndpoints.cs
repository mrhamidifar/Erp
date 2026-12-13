using System.Globalization;
using System.Text;
using Erp.Application.Security;
using Erp.Contracts.Security;

namespace Erp.Api.Security;

public static class SecurityPermissionKeys
{
    public const string UsersView = "security.users.user_list.main.view";
    public const string UsersCreate = "security.users.user_list.main.create";
    public const string UsersEdit = "security.users.user_list.main.edit";
    public const string UsersDelete = "security.users.user_list.main.delete";
    public const string UsersResetPassword = "security.users.user_list.main.reset_password";
    public const string UsersToggleActive = "security.users.user_list.main.toggle_active";

    public const string RolesView = "security.roles.role_list.main.view";
    public const string RolesCreate = "security.roles.role_list.main.create";
    public const string RolesEdit = "security.roles.role_list.main.edit";
    public const string RolesDelete = "security.roles.role_list.main.delete";
    public const string RolePermissionsView = "security.roles.role_permissions.tree.view";
    public const string RolePermissionsEdit = "security.roles.role_permissions.tree.edit";

    public const string NodesView = "security.permissions.node_tree.main.view";
    public const string NodesCreate = "security.permissions.node_tree.main.create";
    public const string NodesEdit = "security.permissions.node_tree.main.edit";
    public const string NodesDelete = "security.permissions.node_tree.main.delete";

    public const string AuditView = "security.audit.login_audit.main.view";
    public const string AuditExport = "security.audit.login_audit.main.export";

    public const string SettingsView = "security.settings.security_settings.main.view";
    public const string SettingsEdit = "security.settings.security_settings.main.edit";
}

public static class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);
        var security = app.MapGroup("/api/security").WithTags("Security");
        if (!app.ServiceProvider.GetRequiredService<IConfiguration>().GetValue("Security:Enabled", true))
        {
            security.Map("/{**path}", () => SecurityHttpExtensions.Error(
                StatusCodes.Status503ServiceUnavailable, "security_disabled", "Security administration is disabled."))
                .AllowAnonymous();
            return;
        }

        var users = security.MapGroup("/users");
        users.MapGet("", async (ISecurityAdminService service, CancellationToken ct, string? search = null, int page = 1, int pageSize = 25) =>
            Results.Ok(await service.ListUsersAsync(search, page, pageSize, ct)))
            .RequireAuthorization(SecurityPermissionKeys.UsersView);
        users.MapPost("", async (CreateUserRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Created("/api/security/users", await service.CreateUserAsync(request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.UsersCreate);
        users.MapPut("/{id:int}", async (int id, UpdateUserRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateUserAsync(id, request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.UsersEdit);
        users.MapDelete("/{id:int}", async (int id, ISecurityAdminService service, CancellationToken ct) =>
        {
            await service.DeleteUserAsync(id, ct);
            return Results.NoContent();
        }).RequireAuthorization(SecurityPermissionKeys.UsersDelete);
        users.MapPost("/{id:int}/reset-password", async (int id, ResetPasswordRequest request, ISecurityAdminService service, CancellationToken ct) =>
        {
            await service.ResetPasswordAsync(id, request, ct);
            return Results.NoContent();
        }).RequireAuthorization(SecurityPermissionKeys.UsersResetPassword);
        users.MapPost("/{id:int}/toggle-active", async (int id, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ToggleUserActiveAsync(id, ct)))
            .RequireAuthorization(SecurityPermissionKeys.UsersToggleActive);

        var roles = security.MapGroup("/roles");
        roles.MapGet("", async (ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ListRolesAsync(ct)))
            .RequireAuthorization(SecurityPermissionKeys.RolesView);
        roles.MapPost("", async (RoleRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Created("/api/security/roles", await service.CreateRoleAsync(request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.RolesCreate);
        roles.MapPut("/{id:int}", async (int id, RoleRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateRoleAsync(id, request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.RolesEdit);
        roles.MapDelete("/{id:int}", async (int id, ISecurityAdminService service, CancellationToken ct) =>
        {
            await service.DeleteRoleAsync(id, ct);
            return Results.NoContent();
        }).RequireAuthorization(SecurityPermissionKeys.RolesDelete);
        roles.MapGet("/{id:int}/permissions", async (int id, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.GetRolePermissionsAsync(id, ct)))
            .RequireAuthorization(SecurityPermissionKeys.RolePermissionsView);
        roles.MapPut("/{id:int}/permissions", async (int id, UpdateRolePermissionsRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.SetRolePermissionsAsync(id, request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.RolePermissionsEdit);

        security.MapGet("/permissions/kinds", async (ISecurityAdminService service, CancellationToken ct) => Results.Ok(await service.ListKindsAsync(ct))).RequireAuthorization(SecurityPermissionKeys.NodesView);
        security.MapGet("/permissions/actions", async (ISecurityAdminService service, CancellationToken ct) => Results.Ok(await service.ListActionsAsync(ct))).RequireAuthorization(SecurityPermissionKeys.NodesView);
        var nodes = security.MapGroup("/permissions/nodes");
        nodes.MapGet("", async (ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ListNodesAsync(ct)))
            .RequireAuthorization(SecurityPermissionKeys.NodesView);
        nodes.MapPost("", async (CreateNodeRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Created("/api/security/permissions/nodes", await service.CreateNodeAsync(request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.NodesCreate);
        nodes.MapPut("/{id:int}", async (int id, UpdateNodeRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateNodeAsync(id, request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.NodesEdit);
        nodes.MapPost("/{id:int}/move", async (int id, MoveNodeRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.MoveNodeAsync(id, request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.NodesEdit);
        nodes.MapDelete("/{id:int}", async (int id, ISecurityAdminService service, CancellationToken ct) =>
        {
            await service.DeactivateNodeAsync(id, ct);
            return Results.NoContent();
        }).RequireAuthorization(SecurityPermissionKeys.NodesDelete);

        var settings = security.MapGroup("/settings");
        settings.MapGet("", async (ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.ListSettingsAsync(ct)))
            .RequireAuthorization(SecurityPermissionKeys.SettingsView);
        settings.MapPut("/{key}", async (string key, UpdateSecuritySettingRequest request, ISecurityAdminService service, CancellationToken ct) =>
            Results.Ok(await service.UpdateSettingAsync(key, request, ct)))
            .RequireAuthorization(SecurityPermissionKeys.SettingsEdit);

        var audit = security.MapGroup("/audit");
        audit.MapGet("", async (
            ISecurityAdminService service,
            CancellationToken ct,
            DateTimeOffset? from = null,
            DateTimeOffset? to = null,
            string? userName = null,
            bool? succeeded = null,
            int page = 1,
            int pageSize = 25) =>
            Results.Ok(await service.QueryAuditsAsync(new AuditQuery(from, to, userName, succeeded, page, pageSize), ct)))
            .RequireAuthorization(SecurityPermissionKeys.AuditView);
        audit.MapGet("/export", async (
            ISecurityAdminService service,
            CancellationToken ct,
            DateTimeOffset? from = null,
            DateTimeOffset? to = null,
            string? userName = null,
            bool? succeeded = null) =>
        {
            var csv = await service.ExportAuditsCsvAsync(new AuditQuery(from, to, userName, succeeded, 1, 200), ct);
            var name = $"login-audit-{DateTimeOffset.UtcNow.ToString("yyyyMMddHHmmss", CultureInfo.InvariantCulture)}.csv";
            return Results.File(Encoding.UTF8.GetBytes(csv), "text/csv; charset=utf-8", name);
        }).RequireAuthorization(SecurityPermissionKeys.AuditExport);
    }
}
