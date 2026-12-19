using Erp.Domain.Common.Auditing;

namespace Erp.Domain.Security;

public sealed class ActionCatalog : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int SortOrder { get; set; }
}
