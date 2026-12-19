namespace Erp.Domain.Common.Auditing;

public interface IAuditedEntity
{
    int? CreatedBy { get; set; }
    DateTimeOffset CreatedAt { get; set; }
    int? ModifiedBy { get; set; }
    DateTimeOffset? ModifiedAt { get; set; }
    int? DeletedBy { get; set; }
    DateTimeOffset? DeletedAt { get; set; }
}

public abstract class AuditedEntity : IAuditedEntity
{
    public int? CreatedBy { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public int? ModifiedBy { get; set; }
    public DateTimeOffset? ModifiedAt { get; set; }
    public int? DeletedBy { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
}
