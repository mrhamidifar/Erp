using Bunit;
using Erp.UI.Shared.Desktop;
using Erp.UI.Shared.Desktop.State;
using Erp.UI.Shared.Registry;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace Erp.UI.Shared.Tests;

public class AsyncDiscoveryTests
{
    private static BunitContext Context(IWindowRegistry registry)
    {
        var ctx = new BunitContext();
        ctx.JSInterop.Mode = JSRuntimeMode.Loose;
        ctx.Services.AddMudServices();
        ctx.Services.AddScoped<DesktopState>();
        ctx.Services.AddSingleton(registry);
        return ctx;
    }

    [Fact]
    public async Task DeepLinkWaitsForDiscoveryAndFocusesExistingInstance()
    {
        var registry = new DeferredRegistry();
        await using var ctx = Context(registry);
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        Assert.Empty(ctx.Services.GetRequiredService<DesktopState>().Windows);
        registry.Completion.SetResult(await new InMemoryWindowRegistry().GetWindowsAsync(CancellationToken.None));
        cut.WaitForAssertion(() => Assert.Single(cut.FindAll("[data-code='about']")));
        await cut.InvokeAsync(() => cut.Instance.Shortcut("palette"));
        cut.Find("[data-result='about']").Click();
        Assert.Single(ctx.Services.GetRequiredService<DesktopState>().Windows);
    }

    [Theory]
    [InlineData("desktop")]
    [InlineData("launcher")]
    [InlineData("palette")]
    public async Task DisposalCancelsPendingDiscovery(string consumer)
    {
        var registry = new DeferredRegistry();
        await using var ctx = Context(registry);
        if (consumer == "desktop") ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        else if (consumer == "launcher") ctx.Render<ErpLauncher>();
        else ctx.Render<ErpCommandPalette>();
        Assert.NotEmpty(registry.Tokens);
        await ctx.DisposeComponentsAsync();
        Assert.All(registry.Tokens, token => Assert.True(token.IsCancellationRequested));
        registry.Completion.TrySetCanceled();
    }

    [Fact]
    public async Task InMemoryDiscoveryHonorsCancellation()
    {
        using var cancel = new CancellationTokenSource();
        cancel.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => new InMemoryWindowRegistry().GetWindowsAsync(cancel.Token));
    }

    [Fact]
    public async Task WindowControlsHaveCloseMaximizeMinimizeDomOrder()
    {
        await using var ctx = Context(new InMemoryWindowRegistry());
        var cut = ctx.Render<ErpDesktop>(p => p.Add(x => x.Code, "about"));
        cut.WaitForAssertion(() => Assert.Equal(new[] { "بستن", "بزرگ کردن", "کوچک کردن" }, cut.FindAll(".window-actions button").Select(x => x.GetAttribute("aria-label"))));
    }

    private sealed class DeferredRegistry : IWindowRegistry
    {
        public TaskCompletionSource<IReadOnlyList<WindowDescriptor>> Completion { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public List<CancellationToken> Tokens { get; } = [];
        public Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken)
        {
            Tokens.Add(cancellationToken);
            return Completion.Task.WaitAsync(cancellationToken);
        }
    }
}
