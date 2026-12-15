using Bunit;
using Erp.UI.Shared.Components;
using Erp.UI.Shared.Desktop.Content;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class FormStandardsTests
{
    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        return ctx;
    }

    [Fact]
    public async Task Composition_sample_window_passes_reload_and_resets_filters()
    {
        await using var ctx = Context();
        var cut = ctx.Render<CompositionSampleWindow>();
        var reload = cut.Find(".erp-window-reload");
        var filter = cut.Find("input");
        filter.Change("لوله");
        Assert.Equal("لوله", cut.Find("input").GetAttribute("value"));

        await cut.InvokeAsync(() => reload.Click());
        cut.WaitForAssertion(() => Assert.Equal(5, cut.FindAll("tbody tr").Count));
        cut.WaitForAssertion(() => Assert.Equal("", cut.Find("input").GetAttribute("value") ?? ""));
    }

    [Fact]
    public async Task Crud_page_shows_dirty_dot_only_when_dirty()
    {
        await using var ctx = Context();
        var dirty = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم").Add(x => x.IsDirty, true));
        Assert.NotNull(dirty.Find("[data-dirty-dot]"));
        var clean = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم"));
        Assert.Empty(clean.FindAll("[data-dirty-dot]"));
    }

    [Fact]
    public async Task Dirty_form_asks_before_closing_window_and_blocks_close()
    {
        var state = new DesktopState();
        var descriptor = (await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First();
        var window = state.Open(descriptor);
        await using var ctx = Context();
        var cut = ctx.Render<CascadingValue<WindowContext>>(p => p
            .Add(x => x.Value, new WindowContext(state, window.Id))
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<ErpCrudPage>(0);
                builder.AddAttribute(1, "Title", "فرم");
                builder.AddAttribute(2, "IsDirty", true);
                builder.CloseComponent();
            })));

        var allowed = await cut.InvokeAsync(() => state.RequestCloseAsync(window.Id));
        Assert.False(allowed);
        Assert.Contains(state.Windows, w => w.Id == window.Id);
        cut.WaitForAssertion(() => Assert.NotNull(cut.Find("[data-close-confirm]")));

        await cut.InvokeAsync(() => cut.Find("[data-close-confirm-cancel]").Click());
        Assert.Contains(state.Windows, w => w.Id == window.Id);

        allowed = await cut.InvokeAsync(() => state.RequestCloseAsync(window.Id));
        Assert.False(allowed);
        await cut.InvokeAsync(() => cut.Find("[data-close-confirm-ok]").Click());
        Assert.DoesNotContain(state.Windows, w => w.Id == window.Id);
    }

    [Fact]
    public async Task Clean_form_closes_window_without_asking()
    {
        var state = new DesktopState();
        var descriptor = (await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None)).First();
        var window = state.Open(descriptor);
        await using var ctx = Context();
        var cut = ctx.Render<CascadingValue<WindowContext>>(p => p
            .Add(x => x.Value, new WindowContext(state, window.Id))
            .Add(x => x.ChildContent, (RenderFragment)(builder =>
            {
                builder.OpenComponent<ErpCrudPage>(0);
                builder.AddAttribute(1, "Title", "فرم");
                builder.CloseComponent();
            })));

        var allowed = await cut.InvokeAsync(() => state.RequestCloseAsync(window.Id));
        Assert.True(allowed);
        Assert.DoesNotContain(state.Windows, w => w.Id == window.Id);
        Assert.Empty(cut.FindAll("[data-close-confirm]"));
    }
}
