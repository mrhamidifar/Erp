using Erp.Domain.Security;

using Erp.Domain.Common.Auditing;
namespace Erp.Domain.Ui;

/// <summary>رکورد پین‌شده (علاقه‌مندی) کاربر (ERP-052: int identity + شش فیلد audit).</summary>
public sealed class UserPinnedRecord : AuditedEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string RecordType { get; set; } = "";
    public int RecordId { get; set; }
    public string Title { get; set; } = "";
    public string? Subtitle { get; set; }
}
