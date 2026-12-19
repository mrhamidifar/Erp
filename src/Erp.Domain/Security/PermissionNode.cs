using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class PermissionNode : AuditedEntity
{
    public int Id { get; set; }
    public int? ParentId { get; set; }
    public int NodeKindId { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public string Key { get; set; } = "";
    public int Depth { get; set; }
}
