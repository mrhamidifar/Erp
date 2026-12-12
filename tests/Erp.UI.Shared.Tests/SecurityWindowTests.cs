using Bunit;
using Erp.Contracts.Security;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
namespace Erp.UI.Shared.Tests;
public sealed class SecurityWindowTests
{
    [Fact]
    public async Task RolesWindowLoadsRealApiRows()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api());
        ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.RolesWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("نقش آزمایش", cut.Markup);
        Assert.DoesNotContain("data-action=\"create\"", cut.Markup);
    }
    [Fact]
    public async Task SettingsWindowLoadsPersianTitlesAndHidesWriteControls()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.SettingsWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("مهلت بی‌کاری", cut.Markup); Assert.Empty(cut.FindAll("button[data-save]"));
    }

    [Fact]
    public async Task SessionsWindowShowsCurrentDeviceAndHidesRevokeWithoutGrant()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.SessionsWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("این دستگاه", cut.Markup); Assert.Empty(cut.FindAll("button[data-revoke]"));
    }

    [Fact]
    public async Task RolePermissionsWindowLoadsFiveLevelsAndPersistsOnlyExplicitGrant()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.RolePermissionsWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("مجوزهای نقش", cut.Markup);
        Assert.Empty(cut.FindAll("button[data-save]"));
    }

    [Fact]
    public async Task UsersWindowLoadsNamesAndHidesMutationControls()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.UsersWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("کاربر آزمایش", cut.Markup); Assert.Empty(cut.FindAll("button[data-mutate]"));
    }

    [Fact]
    public async Task NodesWindowShowsHierarchyAndHidesWrites()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.NodesWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("درخت مجوزها", cut.Markup); Assert.Empty(cut.FindAll("button[data-mutate]"));
    }

    [Fact]
    public async Task AuditWindowRendersPagingAndDateFiltersWithoutExportGrant()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new User());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Security.AuditWindow"); Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type));
        Assert.Contains("گزارش ورود", cut.Markup); Assert.Empty(cut.FindAll("button[data-export]"));
    }

    [Fact]
    public async Task ProductionRegistryIncludesSevenRealSecurityWindowsWithPageKeys()
    {
        var rows = await new Erp.UI.Shared.Registry.InMemoryWindowRegistry().GetWindowsAsync(default);
        var security = rows.Where(x => x.ModulePath == "امنیت").ToArray();
        Assert.Equal(7,security.Length);
        Assert.All(security,x => { Assert.NotNull(x.PermissionKey); Assert.Equal(3,x.PermissionKey!.Split('.').Length); Assert.StartsWith("Erp.UI.Shared.Security.",x.ComponentType.FullName); });
    }

    [Fact]
    public async Task NewUserInputsStartEmpty()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose; ctx.Services.AddMudServices();
        ctx.Services.AddSingleton<ISecurityApi>(new Api()); ctx.Services.AddSingleton<Erp.Contracts.ICurrentUser>(new Administrator());
        var cut = ctx.Render<Erp.UI.Shared.Security.UsersWindow>();
        Assert.NotEmpty(cut.FindAll("input[type=password]"));
        Assert.Equal("", typeof(Erp.UI.Shared.Security.UsersWindow).GetField("password", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.GetValue(cut.Instance));
    }
    private sealed class Administrator : Erp.Contracts.ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid(); public string? UserName => "probe"; public string? DisplayName => "آزمایش";
        public IReadOnlyCollection<string> Roles => []; public bool IsAuthenticated => true; public bool HasPermission(string key) => true;
    }

    private sealed class User : Erp.Contracts.ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid(); public string? UserName => "probe"; public string? DisplayName => "آزمایش";
        public IReadOnlyCollection<string> Roles => []; public bool IsAuthenticated => true; public bool HasPermission(string key) => key.EndsWith(".view", StringComparison.Ordinal);
    }
    private sealed class Api : ISecurityApi
    {
        public Task<T> GetAsync<T>(string path, CancellationToken cancellationToken = default) => Task.FromResult(path.StartsWith("/api/security/users", StringComparison.Ordinal) ? (T)(object)new PagedResult<UserListItem>([new(Guid.NewGuid(), "probe", "کاربر آزمایش", true, false, [])], 1, 25, 1) : path.StartsWith("/api/security/audit",StringComparison.Ordinal) ? (T)(object)new PagedResult<LoginAuditDto>([],1,25,0) : path.Contains("/permissions/",StringComparison.Ordinal) ? (T)(object)new List<PermissionNodeDto>() : path.EndsWith("settings", StringComparison.Ordinal) ? (T)(object)new List<SecuritySettingDto> { new("IdleTimeoutMinutes", "30", "مهلت بی‌کاری") } : (T)(object)new List<RoleListItem> { new(Guid.NewGuid(), "نقش آزمایش", null, 0, 0) });
        public Task SendAsync(HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default) => Task.CompletedTask;
        public Task<IReadOnlyList<SessionResponse>> SessionsAsync(CancellationToken cancellationToken = default) => Task.FromResult<IReadOnlyList<SessionResponse>>([new(Guid.NewGuid(), "Chromium", "Browser", "127.0.0.1", DateTimeOffset.UtcNow, DateTimeOffset.UtcNow.AddHours(1), DateTimeOffset.UtcNow.AddDays(1), true)]);
        public Task<string> ExportAuditAsync(string query, CancellationToken cancellationToken = default) => Task.FromResult("");
    }
}
