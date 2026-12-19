using System.Reflection;

using Erp.Domain.Common.Auditing;
namespace Erp.Domain.Tests;

public class SecurityEntityTests
{
    [Theory]
    [InlineData("PermissionNode", "Id,ParentId,NodeKindId,Code,Title,SortOrder,IsActive,Key,Depth")]
    [InlineData("NodeKind", "Id,Code,Title,Depth")]
    [InlineData("ActionCatalog", "Id,Code,Title,SortOrder")]
    [InlineData("RolePermission", "RoleId,NodeId")]
    [InlineData("RefreshToken", "Id,UserId,TokenHash,DeviceName,UserAgent,Ip,CreatedAt,ExpiresAt,AbsoluteExpiresAt,RevokedAt,ReplacedByTokenHash,FamilyId")]
    [InlineData("LoginAudit", "Id,UserName,UserId,Succeeded,Reason,Ip,UserAgent,At")]
    [InlineData("SecuritySetting", "Key,Value,Title")]
    public void Entities_are_plain_and_have_required_fields(string name, string fields)
    {
        var type = Assembly.Load("Erp.Domain").GetType("Erp.Domain.Security." + name);
        Assert.NotNull(type);
        Assert.Equal(typeof(AuditedEntity), type.BaseType);
        foreach (var field in fields.Split(',')) Assert.NotNull(type.GetProperty(field));
    }
}
