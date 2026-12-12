namespace Erp.App.Web.Security;

/// <summary>
/// Server-side state of one browser session. The browser only ever holds the session id
/// inside the Data-Protection-protected authentication cookie; tokens never leave the server.
/// </summary>
public sealed record BffSession(
    string SessionId,
    Guid UserId,
    string UserName,
    string DisplayName,
    IReadOnlyList<string> Roles,
    string AccessToken,
    string RefreshToken,
    DateTimeOffset AccessTokenExpiresAt,
    bool MustChangePassword,
    int IdleTimeoutMinutes)
{
    public SemaphoreSlim RefreshGate { get; } = new(1, 1);
    public DateTimeOffset LastActivity { get; set; } = DateTimeOffset.UtcNow;
    public override string ToString() => "BffSession [redacted]";
}
