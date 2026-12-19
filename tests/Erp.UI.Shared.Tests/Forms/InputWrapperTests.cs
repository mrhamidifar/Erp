using Bunit;
using Erp.UI.Shared.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public sealed class InputWrapperTests
{
    public sealed record Item(int Id, string Title, string Code);

    private static BunitContext Context()
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        return ctx;
    }

    [Fact]
    public async Task TextField_roundtrips_value_changed_immediate_and_validation()
    {
        string? changed = null;
        var value = "مقدار اول";
        await using var ctx = Context();
        var cut = ctx.Render<ErpTextField>(p => p
            .Add(x => x.Label, "نام")
            .Add(x => x.Value, value)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<string>(this, v => changed = v))
            .Add(x => x.Immediate, true)
            .Add(x => x.Error, true)
            .Add(x => x.ErrorText, "خطای اعتبارسنجی"));
        Assert.Equal("مقدار اول", cut.Find("input").GetAttribute("value"));
        cut.Find("input").Input("مقدار دوم");
        cut.WaitForAssertion(() => Assert.Equal("مقدار دوم", changed));
        Assert.Contains("خطای اعتبارسنجی", cut.Markup);
        Assert.Equal("نام", cut.Find("label").TextContent.Trim());
    }

    [Fact]
    public async Task Select_single_and_multi_roundtrip_values()
    {
        int? single = 1;
        IReadOnlyCollection<int>? multi = [1];
        await using var ctx = Context();
        var cut = ctx.Render<ErpSelect<int>>(p => p
            .Add(x => x.Label, "نوع")
            .Add(x => x.Value, 1)
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<int>(this, v => single = v))
            .Add(x => x.MultiSelection, true)
            .Add(x => x.SelectedValues, multi)
            .Add(x => x.SelectedValuesChanged, EventCallback.Factory.Create<IReadOnlyCollection<int>>(this, v => multi = v))
            .Add(x => x.ChildContent, (RenderFragment)(b => { })));
        Assert.Equal(1, single);
        Assert.Equal([1], multi);
        var select = cut.FindComponent<MudBlazor.MudSelect<int>>();
        Assert.NotNull(select);
        await cut.InvokeAsync(() => cut.Instance.SelectedValuesChanged.InvokeAsync(new[] { 2 }));
        Assert.Equal([2], multi);
    }

    [Fact]
    public async Task Autocomplete_roundtrips_text_and_value_and_searches_persian_digits()
    {
        var items = new[] { new Item(1, "کالای الف", "123"), new Item(2, "کالای ب", "456") };
        Item? selected = null;
        await using var ctx = Context();
        var cut = ctx.Render<ErpAutocomplete<Item>>(p => p
            .Add(x => x.Label, "کالا")
            .Add(x => x.Value, items[0])
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<Item>(this, v => selected = v))
            .Add(x => x.SearchFunc, (string s, CancellationToken _) => Task.FromResult<IEnumerable<Item>>(items.Where(i => i.Title.Contains(s) || i.Code.Contains(s))))
            .Add(x => x.ToStringFunc, i => i.Title)
            .Add(x => x.MaxItems, null)
            .Add(x => x.MinCharacters, 0));
        Assert.Equal("کالای الف", cut.Find("input").GetAttribute("value"));
        var auto = cut.FindComponent<MudBlazor.MudAutocomplete<Item>>();
        Assert.Equal(2, (await auto.Instance.SearchFunc!("کالا", default)!).Count());
        Assert.Single(await auto.Instance.SearchFunc!("456", default)!);
        Assert.Empty(await auto.Instance.SearchFunc!("ناموجود", default)!);
        await cut.InvokeAsync(() => auto.Instance.ValueChanged.InvokeAsync(items[1]));
        Assert.Equal(2, selected!.Id);
    }

    [Fact]
    public async Task LookupPicker_searches_full_name_or_code_with_persian_digits_and_drops_stale_id_on_free_text()
    {
        var items = new[] { new Item(1, "کالای آزمایشی", "SKU-025") };
        Item? value = items[0];
        var changes = new List<Item?>();
        await using var ctx = Context();
        var cut = ctx.Render<ErpLookupPicker<Item>>(p => p
            .Add(x => x.Items, items)
            .Add(x => x.TitleFunc, i => i.Title)
            .Add(x => x.CodeFunc, i => i.Code)
            .Add(x => x.Value, items[0])
            .Add(x => x.ValueChanged, EventCallback.Factory.Create<Item>(this, v => { value = v; changes.Add(v); }))
            .Add(x => x.Label, "کالا"));
        var auto = cut.FindComponent<MudBlazor.MudAutocomplete<Item>>();
        Assert.Single(await auto.Instance.SearchFunc!("۲۵", default)!);
        Assert.Single(await auto.Instance.SearchFunc!("sku-025", default)!);
        Assert.Empty(await auto.Instance.SearchFunc!("ناموجود", default)!);
        cut.Find("input").Input("متن آزاد");
        cut.WaitForAssertion(() => Assert.Null(value));
        Assert.Contains(changes, v => v is null);
    }
}
