using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class SecuritySetting : AuditedEntity
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public string Title { get; set; } = "";
}
