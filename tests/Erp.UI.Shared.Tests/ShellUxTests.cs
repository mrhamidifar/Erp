using Bunit;
using Erp.UI.Shared.Desktop;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;
namespace Erp.UI.Shared.Tests;
public class ShellUxTests
{
    private static BunitContext Context()
    {
        var ctx = new BunitContext(); ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices(); ctx.Services.AddScoped<DesktopState>();
        ctx.Services.AddSingleton<IWindowRegistry>(new InMemoryWindowRegistry()); return ctx;
    }
    [Fact] public async Task AllShellIconsAreLocalSvg()
    {
        await using var ctx = Context();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        Assert.Equal(3, cut.FindAll(".window-actions button svg").Count);
        Assert.All(await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None), d => Assert.Contains("<path", d.Icon));
    }
}
