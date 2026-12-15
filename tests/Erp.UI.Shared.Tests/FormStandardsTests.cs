using Bunit;
using Erp.UI.Shared.Desktop.Content;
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
}
