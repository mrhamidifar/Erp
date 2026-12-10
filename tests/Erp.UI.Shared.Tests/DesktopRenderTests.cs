using Bunit;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
namespace Erp.UI.Shared.Tests;
public class DesktopRenderTests
{
    [Fact] public async Task RendersRegistryAndMountedMinimizedWindow()
    {
        await using var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddScoped<DesktopState>();
        ctx.Services.AddSingleton<IWindowRegistry>(new FakeRegistry());
        var type = typeof(Erp.UI.Shared._Imports).Assembly.GetType("Erp.UI.Shared.Desktop.ErpDesktop");
        Assert.NotNull(type);
        var cut = ctx.Render<Microsoft.AspNetCore.Components.DynamicComponent>(p => p.Add(x => x.Type, type!));
        Assert.Contains("آزمایش", cut.Markup);
        var state = ctx.Services.GetRequiredService<DesktopState>();
        var descriptors = await new FakeRegistry().GetWindowsAsync(CancellationToken.None);
        await cut.InvokeAsync(() => state.Open(descriptors[0]));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-window]")));
        var id = state.Windows[0].Id;
        await cut.InvokeAsync(() => state.Minimize(id));
        cut.WaitForAssertion(() => Assert.True(cut.Find("[data-window]").HasAttribute("hidden")));
        await cut.InvokeAsync(() => state.Restore(id));
        cut.WaitForAssertion(() => Assert.False(cut.Find("[data-window]").HasAttribute("hidden")));
    }
    public class TestWindow : Microsoft.AspNetCore.Components.ComponentBase { }
    private class FakeRegistry : IWindowRegistry
    {
        public Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult<IReadOnlyList<WindowDescriptor>>([new("test", "آزمایش", "T", typeof(TestWindow), "تست", new(500,400), new(300,200))]);
        }
    }
}
