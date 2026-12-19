using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class NodeKind : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int Depth { get; set; }
}
