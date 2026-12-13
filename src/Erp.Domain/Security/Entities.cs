namespace Erp.Domain.Security;

public static class NodeKindIds
{
    public const int Module = 1;
    public const int SubModule = 2;
    public const int Page = 3;
    public const int PageContent = 4;
    public const int Action = 5;
    public const int MaxDepth = Action;

    public static int FromDepth(int depth) => depth is >= Module and <= MaxDepth
        ? depth
        : throw new ArgumentOutOfRangeException(nameof(depth), "Permission hierarchy depth must be between 1 and 5.");
}

public sealed class NodeKind : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int Depth { get; set; }
}

public sealed class ActionCatalog : AuditedEntity
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string Title { get; set; } = "";
    public int SortOrder { get; set; }
}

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

public sealed class RolePermission : AuditedEntity
{
    public int Id { get; set; }
    public int RoleId { get; set; }
    public int NodeId { get; set; }
}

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

public sealed class SecuritySetting : AuditedEntity
{
    public int Id { get; set; }
    public string Key { get; set; } = "";
    public string Value { get; set; } = "";
    public string Title { get; set; } = "";
}
