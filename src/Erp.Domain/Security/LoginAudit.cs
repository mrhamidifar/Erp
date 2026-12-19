using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class LoginAudit : AuditedEntity
{
    public int Id { get; set; }
    public string UserName { get; set; } = "";
    public int? UserId { get; set; }
    public bool Succeeded { get; set; }
    public string? Reason { get; set; }
    public string? Ip { get; set; }
    public string? UserAgent { get; set; }
    public DateTimeOffset At { get; set; }
}
