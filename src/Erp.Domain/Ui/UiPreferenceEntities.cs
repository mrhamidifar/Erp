using Erp.Domain.Security;

namespace Erp.Domain.Ui;

/// <summary>نمای گرید ذخیره‌شدهٔ یک کاربر (ERP-052: int identity + شش فیلد audit).</summary>
public sealed class UserGridView : AuditedEntity
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public string GridKey { get; set; } = "";
    public string Name { get; set; } = "";
    public string HiddenColumnsJson { get; set; } = "[]";
    public string ColumnOrderJson { get; set; } = "[]";
    public string? SortProperty { get; set; }
    public bool SortDescending { get; set; }
    public string? FiltersJson { get; set; }
}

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
