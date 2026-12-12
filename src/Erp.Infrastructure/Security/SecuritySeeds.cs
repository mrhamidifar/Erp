using Erp.Domain.Security;
using Microsoft.EntityFrameworkCore;

namespace Erp.Infrastructure.Security;

internal static class SecuritySeeds
{
    internal static readonly Guid AdministratorRoleId = new("00000000-0000-0000-0000-000000000001");

    internal static readonly (int Id, string Code, string Title, int Depth)[] Kinds =
    [
        (1, "module", "ماژول", 1),
        (2, "sub_module", "زیرماژول", 2),
        (3, "page", "صفحه", 3),
        (4, "page_content", "محتوا", 4),
        (5, "action", "عملیات", 5)
    ];

    internal static readonly (int Id, string Code, string Title, int SortOrder)[] Actions =
    [
        (1, "view", "مشاهده", 1),
        (2, "create", "ایجاد", 2),
        (3, "edit", "ویرایش", 3),
        (4, "delete", "حذف", 4),
        (5, "export", "خروجی", 5),
        (6, "print", "چاپ", 6),
        (7, "approve", "تأیید", 7),
        (8, "reject", "رد", 8),
        (9, "assign", "تخصیص", 9),
        (10, "reset_password", "بازنشانی رمز", 10),
        (11, "toggle_active", "فعال/غیرفعال", 11),
        (12, "revoke", "ابطال", 12)
    ];

    internal static readonly (string Key, string Value, string Title)[] Settings =
    [
        ("AccessTokenMinutes", "15", "عمر توکن دسترسی (دقیقه)"),
        ("RefreshSlidingHours", "8", "عمر لغزان refresh (ساعت)"),
        ("RefreshAbsoluteDays", "7", "عمر مطلق refresh (روز)"),
        ("LockoutAttempts", "5", "تعداد تلاش ناموفق تا قفل"),
        ("LockoutMinutes", "15", "مدت قفل حساب (دقیقه)"),
        ("IdleTimeoutMinutes", "30", "مهلت بی‌کاری (دقیقه)"),
        ("PasswordMinLength", "8", "حداقل طول رمز"),
        ("PermissionVersion", "1", "نسخهٔ مجوزها")
    ];

    private static readonly Dictionary<string, string> TitleMap = new(StringComparer.Ordinal)
    {
        ["security"] = "امنیت",
        ["users"] = "کاربران",
        ["user_list"] = "فهرست کاربران",
        ["roles"] = "نقش‌ها",
        ["role_list"] = "فهرست نقش‌ها",
        ["role_permissions"] = "مجوزهای نقش",
        ["tree"] = "درخت مجوزها",
        ["permissions"] = "مجوزها",
        ["node_tree"] = "درخت مجوزها",
        ["sessions"] = "نشست‌ها",
        ["my_sessions"] = "نشست‌های من",
        ["audit"] = "گزارش ورود",
        ["login_audit"] = "لاگ ورود",
        ["settings"] = "تنظیمات امنیت",
        ["security_settings"] = "تنظیمات امنیت",
        ["main"] = "اصلی"
    };

    internal static readonly (string Path, string[] Actions)[] Paths =
    [
        ("security.users.user_list.main", ["view", "create", "edit", "delete", "reset_password", "toggle_active"]),
        ("security.roles.role_list.main", ["view", "create", "edit", "delete"]),
        ("security.roles.role_permissions.tree", ["view", "edit"]),
        ("security.permissions.node_tree.main", ["view", "create", "edit", "delete"]),
        ("security.sessions.my_sessions.main", ["view", "revoke"]),
        ("security.audit.login_audit.main", ["view", "export"]),
        ("security.settings.security_settings.main", ["view", "edit"])
    ];

    internal static void Configure(ModelBuilder b)
    {
        b.Entity<NodeKind>().HasData(Kinds.Select(k => new NodeKind { Id = k.Id, Code = k.Code, Title = k.Title, Depth = k.Depth }));
        b.Entity<ActionCatalog>().HasData(Actions.Select(a => new ActionCatalog { Id = a.Id, Code = a.Code, Title = a.Title, SortOrder = a.SortOrder }));
        b.Entity<SecuritySetting>().HasData(Settings.Select(s => new SecuritySetting { Key = s.Key, Value = s.Value, Title = s.Title }));

        var actionTitles = Actions.ToDictionary(a => a.Code, a => a.Title, StringComparer.Ordinal);
        var nodes = new List<PermissionNode>();
        foreach (var (path, actions) in Paths)
        foreach (var action in actions)
        {
            var segments = (path + "." + action).Split('.');
            Guid? parent = null;
            for (var i = 0; i < segments.Length; i++)
            {
                var key = string.Join('.', segments.Take(i + 1));
                var node = nodes.SingleOrDefault(x => x.Key == key);
                if (node is null)
                {
                    var code = segments[i];
                    var depth = i + 1;
                    var title = depth == NodeKindIds.Action
                        ? actionTitles[code]
                        : TitleMap.GetValueOrDefault(code, code);
                    node = new PermissionNode
                    {
                        Id = new Guid($"10000000-0000-0000-0000-{nodes.Count + 1:000000000000}"),
                        ParentId = parent,
                        Code = code,
                        Key = key,
                        Title = title,
                        Depth = depth,
                        NodeKindId = NodeKindIds.FromDepth(depth),
                        SortOrder = nodes.Count(x => x.ParentId == parent)
                    };
                    nodes.Add(node);
                }

                parent = node.Id;
            }
        }

        b.Entity<PermissionNode>().HasData(nodes);
        b.Entity<ApplicationRole>().HasData(new ApplicationRole
        {
            Id = AdministratorRoleId,
            Name = "administrator",
            NormalizedName = "ADMINISTRATOR",
            Description = "مدیر امنیت",
            ConcurrencyStamp = "initial-administrator-role"
        });
        b.Entity<RolePermission>().HasData(new RolePermission
        {
            RoleId = AdministratorRoleId,
            NodeId = nodes.Single(x => x.Key == "security").Id
        });
    }
}
