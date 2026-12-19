using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class RolePermission : AuditedEntity
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public int NodeId { get; set; }
}
