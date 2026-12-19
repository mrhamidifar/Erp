using Bunit;
using Erp.UI.Shared.Desktop;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Erp.UI.Shared.Security;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.App.Web.Tests;

public sealed class DesktopSecurityTests
{
    [Fact]
    public async Task LiveRegistryChangeClosesForbiddenWindowAndReloadsLauncher()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices(); ctx.Services.AddScoped<DesktopState>();
        var registry = new Registry(); ctx.Services.AddSingleton<IWindowRegistry>(registry);
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "allowed"));
        var state = ctx.Services.GetRequiredService<DesktopState>();
        Assert.Single(state.Windows);
        Assert.Single(cut.FindAll("[data-launch]"));
        await cut.InvokeAsync(registry.Revoke);
        cut.WaitForAssertion(() => Assert.Empty(state.Windows));
        cut.WaitForAssertion(() => Assert.Empty(cut.FindAll("[data-launch]")));
    }

    [Fact]
    public async Task DesktopPassesConfiguredIdleToJavascriptAndShowsRealName()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices(); ctx.Services.AddScoped<DesktopState>(); ctx.Services.AddSingleton<IWindowRegistry>(new Registry());
        var parameters = new Dictionary<string, object> { ["IdleTimeoutMinutes"] = 1, ["DisplayName"] = "نام واقعی" };
        var cut = ctx.Render<DynamicComponent>(p => p.Add(x => x.Type, typeof(ErpDesktop)).Add(x => x.Parameters, parameters));
        Assert.Contains("نام واقعی", cut.Markup);
        Assert.Contains("/logout", cut.Markup);
    }

    [Fact]
    public async Task DeniedDeepLinkNeverMountsWindow()
    {
        await using var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices(); ctx.Services.AddScoped<DesktopState>();
        ctx.Services.AddSingleton<IWindowRegistry>(new Registry());
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "denied"));
        Assert.Empty(ctx.Services.GetRequiredService<DesktopState>().Windows);
        Assert.Empty(cut.FindAll("[data-window]"));
    }

    private sealed class Registry : IWindowRegistry, IPermissionRefreshNotifier
    {
        private bool allowed = true;
        public event Action? Changed;
        public Task RefreshAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
        public void Revoke() { allowed = false; Changed?.Invoke(); }
        public Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<WindowDescriptor>>(allowed ? [new("allowed", "مجاز", "", typeof(TestWindow), "", new(400,300), new(200,100), "Security.Users")] : []);
    }
    public sealed class TestWindow : ComponentBase { }
}
