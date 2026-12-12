using Erp.App.Web.Security;
using Erp.Contracts;
using Erp.UI.Shared.Registry;

namespace Erp.App.Web.Tests;

public sealed class PermissionTests
{
    [Fact]
    public async Task MissingPageKeyIsDeniedAndGrantedAncestorIsAllowed()
    {
        var registry = new PermissionWindowRegistry(new Registry(), new User());
        var windows = await registry.GetWindowsAsync(default);
        Assert.Equal(new[] { "allowed" }, windows.Select(w => w.Code));
    }
    private sealed class Registry : IWindowRegistry
    {
        public Task<IReadOnlyList<WindowDescriptor>> GetWindowsAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<WindowDescriptor>>([
            new("missing", "Missing", "", typeof(object), "", new(1,1), new(1,1)),
            new("allowed", "Allowed", "", typeof(object), "", new(1,1), new(1,1), "Security.Users"),
            new("denied", "Denied", "", typeof(object), "", new(1,1), new(1,1), "Sales.Orders")]);
    }
    private sealed class User : ICurrentUser
    {
        public Guid? UserId => Guid.NewGuid(); public string? UserName => "probe"; public string? DisplayName => "آزمایش";
        public IReadOnlyCollection<string> Roles => []; public bool IsAuthenticated => true;
        public bool HasPermission(string key) => key == "Security" || key.StartsWith("Security.", StringComparison.Ordinal);
    }
}
