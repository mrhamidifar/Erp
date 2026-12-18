using Erp.Contracts;
using Erp.Contracts.Security;
using Erp.UI.Shared.Security;
using Microsoft.AspNetCore.Components.Authorization;

namespace Erp.App.Web.Security;

/// <summary>
/// The signed-in user as seen by Erp.UI.Shared. Loaded from GET /api/me at circuit start and
/// refreshed on demand so PermissionVersion changes apply without a new login.
/// </summary>
public sealed class BffCurrentUser(
    AuthenticationStateProvider authenticationState,
    BffApiClient api,
    BffSessionContext context,
    IConfiguration? configuration = null) : ICurrentUser, IPermissionRefreshNotifier
{
    private HashSet<string> permissionKeys = new(StringComparer.Ordinal);
    private List<string> roles = [];

    public int? UserId { get; private set; }
    public string? UserName { get; private set; }
    public string? DisplayName { get; private set; }
    public IReadOnlyCollection<string> Roles => roles;
    public IReadOnlyList<string> PermissionKeys => permissionKeys.ToArray();
    public bool IsAuthenticated => UserId is not null;
    public bool MustChangePassword { get; private set; }
    public long PermissionVersion { get; private set; }
    public int IdleTimeoutMinutes { get; private set; } = 30;
    public int AccessTokenMinutes { get; private set; } = 15;

    public event Action? Changed;

    public async Task LoadAsync(CancellationToken cancellationToken = default)
    {
        if (configuration?.GetValue("Security:Enabled", true) != false && context.SessionId is null)
        {
            var state = await authenticationState.GetAuthenticationStateAsync();
            context.SessionId = state.User.FindFirst(BffTokenProvider.SessionIdClaim)?.Value
                ?? throw new BffSessionExpiredException();
        }

        var me = await api.GetMeAsync(cancellationToken) ?? throw new BffSessionExpiredException();
        Apply(me);
    }

    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var me = await api.GetMeAsync(cancellationToken) ?? throw new BffSessionExpiredException();
        Apply(me);
    }

    private void Apply(MeResponse me)
    {
        UserId = me.Id;
        UserName = me.UserName;
        DisplayName = me.DisplayName;
        roles = [.. me.Roles];
        permissionKeys = new HashSet<string>(me.PermissionKeys, StringComparer.Ordinal);
        PermissionVersion = me.PermissionVersion;
        MustChangePassword = configuration?.GetValue("Security:Enabled", true) != false && me.MustChangePassword;
        IdleTimeoutMinutes = configuration?.GetValue("Security:Enabled", true) == false ? 0 : me.IdleTimeoutMinutes;
        AccessTokenMinutes = me.AccessTokenMinutes;
        Changed?.Invoke();
    }

    /// <summary>Same prefix rule as the API: an exact key or any granted ancestor key.</summary>
    public bool HasPermission(string key)
    {
        if (configuration?.GetValue("Security:Enabled", true) == false) return true;

        if (string.IsNullOrWhiteSpace(key) || permissionKeys.Count == 0)
        {
            return false;
        }

        var index = key.Length;
        while (index > 0)
        {
            if (permissionKeys.Contains(key[..index]))
            {
                return true;
            }

            index = key.LastIndexOf('.', index - 1);
        }

        return false;
    }
}
