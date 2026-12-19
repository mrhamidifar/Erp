using Bunit;
using Erp.UI.Shared.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class KeyboardShortcutTests
{
    public sealed record Row(int Id, string Name);

    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        return ctx;
    }

    [Fact]
    public async Task Save_shortcut_invokes_SaveRequested()
    {
        await using var ctx = Context();
        var saves = 0;
        var cut = ctx.Render<ErpCrudPage>(p => p
            .Add(x => x.Title, "فرم")
            .Add(x => x.SaveRequested, EventCallback.Factory.Create(this, () => saves++)));
        var shell = cut.FindComponent<ErpWindowContent>();
        await cut.InvokeAsync(() => shell.Instance.OnShortcut("save"));
        Assert.Equal(1, saves);
    }

    [Fact]
    public async Task Save_shortcut_without_form_handler_is_noop()
    {
        await using var ctx = Context();
        var cut = ctx.Render<ErpCrudPage>(p => p.Add(x => x.Title, "فرم"));
        var shell = cut.FindComponent<ErpWindowContent>();
        await cut.InvokeAsync(() => shell.Instance.OnShortcut("save"));
        Assert.NotNull(shell);
    }

    [Fact]
    public async Task Grid_F2_invokes_EditRequested_for_the_active_row()
    {
        var rows = new[] { new Row(1, "اول"), new Row(2, "دوم") };
        Row? edited = null;
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.EditRequested, r => { edited = r; return Task.CompletedTask; })
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        await cut.InvokeAsync(() => cut.Instance.OnShortcut("f2:1"));
        Assert.Equal(rows[1], edited);
    }

    [Fact]
    public async Task Grid_F2_without_handler_or_row_is_noop()
    {
        var rows = new[] { new Row(1, "اول") };
        await using var ctx = Context();
        var cut = ctx.Render<ErpDataGrid<Row>>(p => p
            .Add(x => x.ServerData, (GridState<Row> state, CancellationToken _) =>
                Task.FromResult(new GridData<Row> { Items = rows, TotalItems = rows.Length })));
        cut.WaitForAssertion(() => Assert.NotEmpty(cut.FindAll("tbody tr")));
        await cut.InvokeAsync(() => cut.Instance.OnShortcut("f2:0"));
        await cut.InvokeAsync(() => cut.Instance.OnShortcut("f2:99"));
    }
}
