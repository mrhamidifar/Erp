using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class RefreshToken : AuditedEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public Guid FamilyId { get; set; }
    public string TokenHash { get; set; } = "";
    public string? DeviceName { get; set; }
    public string? UserAgent { get; set; }
    public string? Ip { get; set; }
    public DateTimeOffset ExpiresAt { get; set; }
    public DateTimeOffset AbsoluteExpiresAt { get; set; }
    public DateTimeOffset? RevokedAt { get; set; }
    public int? ReplacedByTokenId { get; set; }
    public string? ReplacedByTokenHash { get; set; }
}
