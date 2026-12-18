using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Erp.Contracts.Security;

namespace Erp.Api.Tests;

[Collection("API configuration")]
public class SecurityApiTests(ErpApiFactory factory) : IClassFixture<ErpApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task Catalogs_are_real_and_permission_protected()
    {
        var client = await factory.CreateApiClientAsync();
        var login = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        Authorize(client, login.AccessToken);
        var kinds = await client.GetAsync("/api/security/permissions/kinds"); Assert.Equal(HttpStatusCode.OK,kinds.StatusCode);
        var kindRows = await kinds.Content.ReadFromJsonAsync<List<NodeKindDto>>(); Assert.Equal(5,kindRows!.Count);
        var actions = await client.GetAsync("/api/security/permissions/actions"); Assert.Equal(HttpStatusCode.OK,actions.StatusCode);
        var actionRows = await actions.Content.ReadFromJsonAsync<List<ActionCatalogDto>>(); Assert.Equal(12,actionRows!.Count);
        var viewer = await LoginAsync(client, ErpApiFactory.ViewerUserName, ErpApiFactory.ViewerPassword); Authorize(client,viewer.AccessToken);
        Assert.Equal(HttpStatusCode.Forbidden,(await client.GetAsync("/api/security/permissions/actions")).StatusCode);
    }

    [Fact]
    public async Task Anonymous_request_is_rejected_with_a_json_envelope()
    {
        var client = await factory.CreateApiClientAsync();
        var response = await client.GetAsync("/api/security/users");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.Equal("unauthorized", body.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task Authenticated_user_without_a_grant_is_forbidden()
    {
        var client = await factory.CreateApiClientAsync();
        var tokens = await LoginAsync(client, ErpApiFactory.ViewerUserName, ErpApiFactory.ViewerPassword);
        Authorize(client, tokens.AccessToken);

        var denied = await client.GetAsync("/api/security/users");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        using (var body = await ReadJsonAsync(denied))
        {
            Assert.Equal("forbidden", body.RootElement.GetProperty("code").GetString());
        }

        var me = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);
        using var profile = await ReadJsonAsync(me);
        Assert.Equal(ErpApiFactory.ViewerUserName, profile.RootElement.GetProperty("userName").GetString());
        Assert.Equal(0, profile.RootElement.GetProperty("permissionKeys").GetArrayLength());
    }

    [Fact]
    public async Task Granted_operator_can_list_users()
    {
        var client = await factory.CreateApiClientAsync();
        var tokens = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        Authorize(client, tokens.AccessToken);

        var response = await client.GetAsync("/api/security/users?search=operator&page=1&pageSize=10");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        Assert.InRange(body.RootElement.GetProperty("total").GetInt32(), 1, int.MaxValue);
        Assert.Equal(ErpApiFactory.OperatorUserName, body.RootElement.GetProperty("items")[0].GetProperty("userName").GetString());
    }

    [Fact]
    public async Task Pending_password_change_blocks_admin_endpoints_until_the_password_is_changed()
    {
        var client = await factory.CreateApiClientAsync();
        var initial = await LoginAsync(client, ErpApiFactory.NewbieUserName, ErpApiFactory.NewbiePassword);
        Assert.True(initial.MustChangePassword);
        Authorize(client, initial.AccessToken);

        var blocked = await client.GetAsync("/api/security/users");
        Assert.Equal(HttpStatusCode.Forbidden, blocked.StatusCode);
        using (var body = await ReadJsonAsync(blocked))
        {
            Assert.Equal("password_change_required", body.RootElement.GetProperty("code").GetString());
        }

        var me = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, me.StatusCode);

        var sessions = await client.GetAsync("/api/security/sessions");
        Assert.Equal(HttpStatusCode.OK, sessions.StatusCode);

        var wrongCurrent = await client.PostAsJsonAsync(
            "/api/auth/change-password",
            new ChangePasswordRequest("not-the-current-password", ErpApiFactory.ChangedPassword),
            Json);
        Assert.Equal(HttpStatusCode.BadRequest, wrongCurrent.StatusCode);
        using (var body = await ReadJsonAsync(wrongCurrent))
        {
            Assert.Equal("invalid_current_password", body.RootElement.GetProperty("code").GetString());
        }

        var changed = await client.PostAsJsonAsync(
            "/api/auth/change-password",
            new ChangePasswordRequest(ErpApiFactory.NewbiePassword, ErpApiFactory.ChangedPassword),
            Json);
        Assert.Equal(HttpStatusCode.NoContent, changed.StatusCode);

        var oldPassword = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(ErpApiFactory.NewbieUserName, ErpApiFactory.NewbiePassword, "xunit"),
            Json);
        Assert.Equal(HttpStatusCode.Unauthorized, oldPassword.StatusCode);

        var refreshed = await LoginAsync(client, ErpApiFactory.NewbieUserName, ErpApiFactory.ChangedPassword);
        Assert.False(refreshed.MustChangePassword);
        Authorize(client, refreshed.AccessToken);

        var stillDenied = await client.GetAsync("/api/security/users");
        Assert.Equal(HttpStatusCode.Forbidden, stillDenied.StatusCode);
        using (var body = await ReadJsonAsync(stillDenied))
        {
            Assert.Equal("forbidden", body.RootElement.GetProperty("code").GetString());
        }

        var meAfterChange = await client.GetAsync("/api/me");
        Assert.Equal(HttpStatusCode.OK, meAfterChange.StatusCode);
        using var profile = await ReadJsonAsync(meAfterChange);
        Assert.False(profile.RootElement.GetProperty("mustChangePassword").GetBoolean());

        var revoked = await client.PostAsJsonAsync(
            "/api/auth/refresh",
            new RefreshRequest(initial.RefreshToken),
            Json);
        Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
    }

    [Fact]
    public async Task Reused_refresh_token_revokes_the_family_and_is_audited()
    {
        var client = await factory.CreateApiClientAsync();
        var login = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);

        var rotated = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(login.RefreshToken), Json);
        Assert.Equal(HttpStatusCode.OK, rotated.StatusCode);
        using var rotatedBody = await ReadJsonAsync(rotated);
        var nextRefresh = rotatedBody.RootElement.GetProperty("refreshToken").GetString();
        Assert.NotNull(nextRefresh);
        Assert.NotEqual(login.RefreshToken, nextRefresh);

        var reuse = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(login.RefreshToken), Json);
        Assert.Equal(HttpStatusCode.Unauthorized, reuse.StatusCode);

        var familyRevoked = await client.PostAsJsonAsync("/api/auth/refresh", new RefreshRequest(nextRefresh!), Json);
        Assert.Equal(HttpStatusCode.Unauthorized, familyRevoked.StatusCode);

        var fresh = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        Authorize(client, fresh.AccessToken);
        var audit = await client.GetAsync("/api/security/audit?userName=operator&succeeded=false&page=1&pageSize=50");
        Assert.Equal(HttpStatusCode.OK, audit.StatusCode);
        using var auditBody = await ReadJsonAsync(audit);
        var reasons = auditBody.RootElement.GetProperty("items").EnumerateArray()
            .Select(x => x.GetProperty("reason").GetString())
            .ToList();
        Assert.Contains("refresh_reuse", reasons);
    }

    [Fact]
    public async Task Repeated_failed_logins_lock_the_account()
    {
        var client = await factory.CreateApiClientAsync();

        for (var attempt = 1; attempt <= 4; attempt++)
        {
            var failed = await client.PostAsJsonAsync(
                "/api/auth/login",
                new LoginRequest(ErpApiFactory.LockoutUserName, "wrong-password-" + attempt, "xunit"),
                Json);
            Assert.Equal(HttpStatusCode.Unauthorized, failed.StatusCode);
        }

        var locked = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(ErpApiFactory.LockoutUserName, "wrong-password-5", "xunit"),
            Json);
        Assert.Equal((HttpStatusCode)423, locked.StatusCode);
        using (var body = await ReadJsonAsync(locked))
        {
            Assert.Equal("locked_out", body.RootElement.GetProperty("code").GetString());
        }

        var correctWhileLocked = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(ErpApiFactory.LockoutUserName, ErpApiFactory.LockoutPassword, "xunit"),
            Json);
        Assert.Equal((HttpStatusCode)423, correctWhileLocked.StatusCode);
    }

    [Fact]
    public async Task Permission_node_create_and_rename_rewrite_the_stored_key()
    {
        var client = await factory.CreateApiClientAsync();
        var tokens = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        Authorize(client, tokens.AccessToken);

        var nodes = await client.GetAsync("/api/security/permissions/nodes");
        Assert.Equal(HttpStatusCode.OK, nodes.StatusCode);
        using var nodesBody = await ReadJsonAsync(nodes);
        var securityId = nodesBody.RootElement.EnumerateArray()
            .Single(x => x.GetProperty("key").GetString() == "security")
            .GetProperty("id")
            .GetInt32();

        var created = await client.PostAsJsonAsync(
            "/api/security/permissions/nodes",
            new CreateNodeRequest(securityId, "tenant", "Tenant"),
            Json);
        Assert.Equal(HttpStatusCode.Created, created.StatusCode);
        using var createdBody = await ReadJsonAsync(created);
        var nodeId = createdBody.RootElement.GetProperty("id").GetInt32();
        Assert.Equal("security.tenant", createdBody.RootElement.GetProperty("key").GetString());
        Assert.Equal(2, createdBody.RootElement.GetProperty("depth").GetInt32());

        var renamed = await client.PutAsJsonAsync(
            $"/api/security/permissions/nodes/{nodeId}",
            new UpdateNodeRequest("tenants", "Tenants"),
            Json);
        Assert.Equal(HttpStatusCode.OK, renamed.StatusCode);
        using var renamedBody = await ReadJsonAsync(renamed);
        Assert.Equal("security.tenants", renamedBody.RootElement.GetProperty("key").GetString());

        var reloaded = await client.GetAsync("/api/security/permissions/nodes");
        Assert.Equal(HttpStatusCode.OK, reloaded.StatusCode);
        using var reloadedBody = await ReadJsonAsync(reloaded);
        Assert.Contains(reloadedBody.RootElement.EnumerateArray(),
            x => x.GetProperty("key").GetString() == "security.tenants");
    }

    [Fact]
    public async Task Audit_export_returns_a_utf8_csv()
    {
        var client = await factory.CreateApiClientAsync();
        var tokens = await LoginAsync(client, ErpApiFactory.OperatorUserName, ErpApiFactory.OperatorPassword);
        Authorize(client, tokens.AccessToken);

        var response = await client.GetAsync("/api/security/audit/export");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/csv", response.Content.Headers.ContentType?.MediaType);

        var csv = (await response.Content.ReadAsStringAsync()).TrimStart('\uFEFF');
        Assert.StartsWith("At,UserName,UserId,Succeeded,Reason,Ip,UserAgent", csv, StringComparison.Ordinal);
        Assert.Contains("operator", csv, StringComparison.Ordinal);
    }

    private static async Task<JsonDocument> ReadJsonAsync(HttpResponseMessage response) =>
        JsonDocument.Parse(await response.Content.ReadAsStringAsync());

    private static async Task<LoginTokens> LoginAsync(HttpClient client, string userName, string password)
    {
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(userName, password, "xunit"),
            Json);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var body = await ReadJsonAsync(response);
        var root = body.RootElement;
        return new LoginTokens(
            root.GetProperty("accessToken").GetString()!,
            root.GetProperty("refreshToken").GetString()!,
            root.GetProperty("mustChangePassword").GetBoolean());
    }

    private static void Authorize(HttpClient client, string accessToken) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

    private sealed record LoginTokens(string AccessToken, string RefreshToken, bool MustChangePassword);
}
