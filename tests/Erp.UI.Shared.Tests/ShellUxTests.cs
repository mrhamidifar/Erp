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
    [Fact] public async Task ContentCanRenameItsCascadedWindow()
    {
        await using var ctx = Context(); var state = ctx.Services.GetRequiredService<DesktopState>();
        var d = (await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None))[0] with { ComponentType = typeof(RenameContent) };
        state.Open(d);
        var cut = ctx.Render<ErpDesktop>();
        cut.Find("[data-rename]").Click();
        Assert.Equal("عنوان سفارشی", cut.Find(".window-titlebar strong").TextContent);
        Assert.Contains("عنوان سفارشی", cut.Find("[data-task]").TextContent);
    }
    public class RenameContent : Microsoft.AspNetCore.Components.ComponentBase
    {
        [Microsoft.AspNetCore.Components.CascadingParameter] public WindowContext Context { get; set; } = default!;
        protected override void BuildRenderTree(Microsoft.AspNetCore.Components.Rendering.RenderTreeBuilder b)
        {
            b.OpenElement(0, "button"); b.AddAttribute(1, "data-rename", "");
            b.AddAttribute(2, "onclick", Microsoft.AspNetCore.Components.EventCallback.Factory.Create(this, () => Context.SetTitle("عنوان سفارشی")));
            b.CloseElement();
        }
    }
    [Fact] public async Task DoubleClickRestoresMaximizedTitlebar()
    {
        await using var ctx = Context(); var state = ctx.Services.GetRequiredService<DesktopState>();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        await cut.InvokeAsync(() => state.Maximize(state.Windows[0].Id, 1366, 704));
        cut.Find(".window-titlebar").DoubleClick();
        Assert.Equal(WindowMode.Normal, state.Windows[0].Mode);
    }
    [Fact] public async Task WelcomeDisappearsEvenWhenWindowMinimized()
    {
        await using var ctx = Context(); var state = ctx.Services.GetRequiredService<DesktopState>();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        await cut.InvokeAsync(() => state.Minimize(state.Windows[0].Id));
        Assert.Empty(cut.FindAll(".desktop-welcome")); Assert.DoesNotContain("ERP / WORKSPACE", cut.Markup);
    }
    [Fact] public async Task TaskbarRetainsOpeningOrderAfterFocus()
    {
        await using var ctx = Context(); var state = ctx.Services.GetRequiredService<DesktopState>();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        var first = state.Windows[0];
        await cut.InvokeAsync(() => { state.Open(first.Descriptor); state.Open(first.Descriptor); state.Focus(first.Id); });
        Assert.Equal(first.Id.ToString(), cut.FindAll("[data-task]")[0].GetAttribute("data-task"));
        Assert.DoesNotContain(":", cut.Find("time").TextContent.Split(':').Last());
        Assert.NotEmpty(cut.FindAll(".mud-chip .mud-avatar"));
    }
    [Fact] public async Task LauncherFiltersAndOmitsEmptyGroups()
    {
        await using var ctx = Context(); var cut = ctx.Render<ErpLauncher>(p => p.Add(x => x.Visible, true));
        cut.Find("input").Input("sample-form");
        Assert.Single(cut.FindAll("[data-launch]")); Assert.Single(cut.FindAll("summary"));
        Assert.Empty(cut.FindAll("h2, small"));
    }
    [Fact] public async Task PaletteArrowDownEnterOpensSecondApplication()
    {
        await using var ctx = Context(); WindowDescriptor? opened = null;
        var cut = ctx.Render<ErpCommandPalette>(p => p.Add(x => x.Visible, true).Add(x => x.OnOpen, (WindowDescriptor d) => opened = d));
        cut.Find("input").KeyDown("ArrowDown"); cut.Find("input").KeyDown("Enter");
        Assert.Equal("sample-form", opened?.Code);
    }
    [Fact] public async Task OpensFromRightWithCappedSizeAnd32Cascade()
    {
        var state = new DesktopState(); state.SetViewport(1000, 600);
        var d = (await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None))[0] with { DefaultSize = new(1200, 800) };
        var a = state.Open(d); var b = state.Open(d);
        Assert.Equal(700, a.Geometry.Width); Assert.Equal(450, a.Geometry.Height);
        Assert.Equal(300, a.Geometry.X); Assert.Equal(0, a.Geometry.Y);
        Assert.Equal(a.Geometry.X - 32, b.Geometry.X); Assert.Equal(32, b.Geometry.Y);
    }
    [Fact] public async Task DuplicateTitlesAreSharedAcrossShell()
    {
        await using var ctx = Context(); var state = ctx.Services.GetRequiredService<DesktopState>();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        var d = state.Windows[0].Descriptor;
        await cut.InvokeAsync(() => { state.Open(d); state.Open(d); });
        Assert.Contains(d.Title + " (۲)", cut.FindAll(".window-titlebar strong").Select(e => e.TextContent));
        Assert.Contains(d.Title + " (۳)", cut.FindAll(".taskbar-windows button").Select(e => e.TextContent.Trim()));
    }
    [Fact] public async Task SpecialWindowOffersRestore()
    {
        await using var ctx = Context(); var state = ctx.Services.GetRequiredService<DesktopState>();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        await cut.InvokeAsync(() => state.Maximize(state.Windows[0].Id, 1366, 704));
        Assert.NotNull(cut.Find(".window-actions button[aria-label='بازگردانی'] svg"));
    }
    [Fact] public async Task AllShellIconsAreLocalSvg()
    {
        await using var ctx = Context();
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        Assert.Equal(3, cut.FindAll(".window-actions button svg").Count);
        Assert.All(await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None), d => Assert.Contains("<path", d.Icon));
    }
}
