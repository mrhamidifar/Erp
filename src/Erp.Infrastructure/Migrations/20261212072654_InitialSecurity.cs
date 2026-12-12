using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Erp.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "security");

            migrationBuilder.CreateTable(
                name: "ActionCatalog",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActionCatalog", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "NodeKind",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Depth = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_NodeKind", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Role",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    Name = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Role", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "SecuritySetting",
                schema: "security",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SecuritySetting", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "User",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    MustChangePassword = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    PasswordHash = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    SecurityStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumber = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "bit", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "bit", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "bit", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_User", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PermissionNode",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ParentId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    NodeKindId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Key = table.Column<string>(type: "nvarchar(400)", maxLength: 400, nullable: false),
                    Depth = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PermissionNode", x => x.Id);
                    table.CheckConstraint("CK_PermissionNode_Code", "LEN([Code]) > 0 AND [Code] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^a-z0-9_]%'");
                    table.CheckConstraint("CK_PermissionNode_Depth", "[Depth] BETWEEN 1 AND 5 AND [NodeKindId] = [Depth] AND (([Depth] = 1 AND [ParentId] IS NULL) OR ([Depth] > 1 AND [ParentId] IS NOT NULL))");
                    table.ForeignKey(
                        name: "FK_PermissionNode_NodeKind_NodeKindId",
                        column: x => x.NodeKindId,
                        principalSchema: "security",
                        principalTable: "NodeKind",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_PermissionNode_PermissionNode_ParentId",
                        column: x => x.ParentId,
                        principalSchema: "security",
                        principalTable: "PermissionNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RoleClaim",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoleClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoleClaim_Role_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "security",
                        principalTable: "Role",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "LoginAudit",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                    Succeeded = table.Column<bool>(type: "bit", nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    At = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LoginAudit", x => x.Id);
                    table.ForeignKey(
                        name: "FK_LoginAudit_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "RefreshToken",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    TokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    DeviceName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    UserAgent = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: true),
                    Ip = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    AbsoluteExpiresAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RefreshToken", x => x.Id);
                    table.UniqueConstraint("AK_RefreshToken_TokenHash", x => x.TokenHash);
                    table.ForeignKey(
                        name: "FK_RefreshToken_RefreshToken_ReplacedByTokenHash",
                        column: x => x.ReplacedByTokenHash,
                        principalSchema: "security",
                        principalTable: "RefreshToken",
                        principalColumn: "TokenHash",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RefreshToken_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UserClaim",
                schema: "security",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ClaimType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    ClaimValue = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserClaim", x => x.Id);
                    table.ForeignKey(
                        name: "FK_UserClaim_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserLogin",
                schema: "security",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderKey = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserLogin", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_UserLogin_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserRole",
                schema: "security",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserRole", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_UserRole_Role_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "security",
                        principalTable: "Role",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_UserRole_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UserToken",
                schema: "security",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    LoginProvider = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Value = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UserToken", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_UserToken_User_UserId",
                        column: x => x.UserId,
                        principalSchema: "security",
                        principalTable: "User",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RolePermission",
                schema: "security",
                columns: table => new
                {
                    RoleId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    NodeId = table.Column<Guid>(type: "uniqueidentifier", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RolePermission", x => new { x.RoleId, x.NodeId });
                    table.ForeignKey(
                        name: "FK_RolePermission_PermissionNode_NodeId",
                        column: x => x.NodeId,
                        principalSchema: "security",
                        principalTable: "PermissionNode",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_RolePermission_Role_RoleId",
                        column: x => x.RoleId,
                        principalSchema: "security",
                        principalTable: "Role",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                schema: "security",
                table: "ActionCatalog",
                columns: new[] { "Id", "Code", "SortOrder", "Title" },
                values: new object[,]
                {
                    { 1, "view", 1, "مشاهده" },
                    { 2, "create", 2, "ایجاد" },
                    { 3, "edit", 3, "ویرایش" },
                    { 4, "delete", 4, "حذف" },
                    { 5, "export", 5, "خروجی" },
                    { 6, "print", 6, "چاپ" },
                    { 7, "approve", 7, "تأیید" },
                    { 8, "reject", 8, "رد" },
                    { 9, "assign", 9, "تخصیص" },
                    { 10, "reset_password", 10, "بازنشانی رمز" },
                    { 11, "toggle_active", 11, "فعال/غیرفعال" },
                    { 12, "revoke", 12, "ابطال" }
                });

            migrationBuilder.InsertData(
                schema: "security",
                table: "NodeKind",
                columns: new[] { "Id", "Code", "Depth", "Title" },
                values: new object[,]
                {
                    { 1, "module", 1, "ماژول" },
                    { 2, "sub_module", 2, "زیرماژول" },
                    { 3, "page", 3, "صفحه" },
                    { 4, "page_content", 4, "محتوا" },
                    { 5, "action", 5, "عملیات" }
                });

            migrationBuilder.InsertData(
                schema: "security",
                table: "Role",
                columns: new[] { "Id", "ConcurrencyStamp", "Description", "Name", "NormalizedName" },
                values: new object[] { new Guid("00000000-0000-0000-0000-000000000001"), "initial-administrator-role", "مدیر امنیت", "administrator", "ADMINISTRATOR" });

            migrationBuilder.InsertData(
                schema: "security",
                table: "SecuritySetting",
                columns: new[] { "Key", "Title", "Value" },
                values: new object[,]
                {
                    { "AccessTokenMinutes", "عمر توکن دسترسی (دقیقه)", "15" },
                    { "IdleTimeoutMinutes", "مهلت بی‌کاری (دقیقه)", "30" },
                    { "LockoutAttempts", "تعداد تلاش ناموفق تا قفل", "5" },
                    { "LockoutMinutes", "مدت قفل حساب (دقیقه)", "15" },
                    { "PasswordMinLength", "حداقل طول رمز", "8" },
                    { "PermissionVersion", "نسخهٔ مجوزها", "1" },
                    { "RefreshAbsoluteDays", "عمر مطلق refresh (روز)", "7" },
                    { "RefreshSlidingHours", "عمر لغزان refresh (ساعت)", "8" }
                });

            migrationBuilder.InsertData(
                schema: "security",
                table: "PermissionNode",
                columns: new[] { "Id", "Code", "Depth", "IsActive", "Key", "NodeKindId", "ParentId", "SortOrder", "Title" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000001"), "security", 1, true, "security", 1, null, 0, "امنیت" },
                    { new Guid("10000000-0000-0000-0000-000000000002"), "users", 2, true, "security.users", 2, new Guid("10000000-0000-0000-0000-000000000001"), 0, "کاربران" },
                    { new Guid("10000000-0000-0000-0000-000000000011"), "roles", 2, true, "security.roles", 2, new Guid("10000000-0000-0000-0000-000000000001"), 1, "نقش‌ها" },
                    { new Guid("10000000-0000-0000-0000-000000000022"), "permissions", 2, true, "security.permissions", 2, new Guid("10000000-0000-0000-0000-000000000001"), 2, "مجوزها" },
                    { new Guid("10000000-0000-0000-0000-000000000029"), "sessions", 2, true, "security.sessions", 2, new Guid("10000000-0000-0000-0000-000000000001"), 3, "نشست‌ها" },
                    { new Guid("10000000-0000-0000-0000-000000000034"), "audit", 2, true, "security.audit", 2, new Guid("10000000-0000-0000-0000-000000000001"), 4, "گزارش ورود" },
                    { new Guid("10000000-0000-0000-0000-000000000039"), "settings", 2, true, "security.settings", 2, new Guid("10000000-0000-0000-0000-000000000001"), 5, "تنظیمات امنیت" }
                });

            migrationBuilder.InsertData(
                schema: "security",
                table: "RolePermission",
                columns: new[] { "NodeId", "RoleId" },
                values: new object[] { new Guid("10000000-0000-0000-0000-000000000001"), new Guid("00000000-0000-0000-0000-000000000001") });

            migrationBuilder.InsertData(
                schema: "security",
                table: "PermissionNode",
                columns: new[] { "Id", "Code", "Depth", "IsActive", "Key", "NodeKindId", "ParentId", "SortOrder", "Title" },
                values: new object[,]
                {
                    { new Guid("10000000-0000-0000-0000-000000000003"), "user_list", 3, true, "security.users.user_list", 3, new Guid("10000000-0000-0000-0000-000000000002"), 0, "فهرست کاربران" },
                    { new Guid("10000000-0000-0000-0000-000000000012"), "role_list", 3, true, "security.roles.role_list", 3, new Guid("10000000-0000-0000-0000-000000000011"), 0, "فهرست نقش‌ها" },
                    { new Guid("10000000-0000-0000-0000-000000000018"), "role_permissions", 3, true, "security.roles.role_permissions", 3, new Guid("10000000-0000-0000-0000-000000000011"), 1, "مجوزهای نقش" },
                    { new Guid("10000000-0000-0000-0000-000000000023"), "node_tree", 3, true, "security.permissions.node_tree", 3, new Guid("10000000-0000-0000-0000-000000000022"), 0, "درخت مجوزها" },
                    { new Guid("10000000-0000-0000-0000-000000000030"), "my_sessions", 3, true, "security.sessions.my_sessions", 3, new Guid("10000000-0000-0000-0000-000000000029"), 0, "نشست‌های من" },
                    { new Guid("10000000-0000-0000-0000-000000000035"), "login_audit", 3, true, "security.audit.login_audit", 3, new Guid("10000000-0000-0000-0000-000000000034"), 0, "لاگ ورود" },
                    { new Guid("10000000-0000-0000-0000-000000000040"), "security_settings", 3, true, "security.settings.security_settings", 3, new Guid("10000000-0000-0000-0000-000000000039"), 0, "تنظیمات امنیت" },
                    { new Guid("10000000-0000-0000-0000-000000000004"), "main", 4, true, "security.users.user_list.main", 4, new Guid("10000000-0000-0000-0000-000000000003"), 0, "اصلی" },
                    { new Guid("10000000-0000-0000-0000-000000000013"), "main", 4, true, "security.roles.role_list.main", 4, new Guid("10000000-0000-0000-0000-000000000012"), 0, "اصلی" },
                    { new Guid("10000000-0000-0000-0000-000000000019"), "tree", 4, true, "security.roles.role_permissions.tree", 4, new Guid("10000000-0000-0000-0000-000000000018"), 0, "درخت مجوزها" },
                    { new Guid("10000000-0000-0000-0000-000000000024"), "main", 4, true, "security.permissions.node_tree.main", 4, new Guid("10000000-0000-0000-0000-000000000023"), 0, "اصلی" },
                    { new Guid("10000000-0000-0000-0000-000000000031"), "main", 4, true, "security.sessions.my_sessions.main", 4, new Guid("10000000-0000-0000-0000-000000000030"), 0, "اصلی" },
                    { new Guid("10000000-0000-0000-0000-000000000036"), "main", 4, true, "security.audit.login_audit.main", 4, new Guid("10000000-0000-0000-0000-000000000035"), 0, "اصلی" },
                    { new Guid("10000000-0000-0000-0000-000000000041"), "main", 4, true, "security.settings.security_settings.main", 4, new Guid("10000000-0000-0000-0000-000000000040"), 0, "اصلی" },
                    { new Guid("10000000-0000-0000-0000-000000000005"), "view", 5, true, "security.users.user_list.main.view", 5, new Guid("10000000-0000-0000-0000-000000000004"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000006"), "create", 5, true, "security.users.user_list.main.create", 5, new Guid("10000000-0000-0000-0000-000000000004"), 1, "ایجاد" },
                    { new Guid("10000000-0000-0000-0000-000000000007"), "edit", 5, true, "security.users.user_list.main.edit", 5, new Guid("10000000-0000-0000-0000-000000000004"), 2, "ویرایش" },
                    { new Guid("10000000-0000-0000-0000-000000000008"), "delete", 5, true, "security.users.user_list.main.delete", 5, new Guid("10000000-0000-0000-0000-000000000004"), 3, "حذف" },
                    { new Guid("10000000-0000-0000-0000-000000000009"), "reset_password", 5, true, "security.users.user_list.main.reset_password", 5, new Guid("10000000-0000-0000-0000-000000000004"), 4, "بازنشانی رمز" },
                    { new Guid("10000000-0000-0000-0000-000000000010"), "toggle_active", 5, true, "security.users.user_list.main.toggle_active", 5, new Guid("10000000-0000-0000-0000-000000000004"), 5, "فعال/غیرفعال" },
                    { new Guid("10000000-0000-0000-0000-000000000014"), "view", 5, true, "security.roles.role_list.main.view", 5, new Guid("10000000-0000-0000-0000-000000000013"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000015"), "create", 5, true, "security.roles.role_list.main.create", 5, new Guid("10000000-0000-0000-0000-000000000013"), 1, "ایجاد" },
                    { new Guid("10000000-0000-0000-0000-000000000016"), "edit", 5, true, "security.roles.role_list.main.edit", 5, new Guid("10000000-0000-0000-0000-000000000013"), 2, "ویرایش" },
                    { new Guid("10000000-0000-0000-0000-000000000017"), "delete", 5, true, "security.roles.role_list.main.delete", 5, new Guid("10000000-0000-0000-0000-000000000013"), 3, "حذف" },
                    { new Guid("10000000-0000-0000-0000-000000000020"), "view", 5, true, "security.roles.role_permissions.tree.view", 5, new Guid("10000000-0000-0000-0000-000000000019"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000021"), "edit", 5, true, "security.roles.role_permissions.tree.edit", 5, new Guid("10000000-0000-0000-0000-000000000019"), 1, "ویرایش" },
                    { new Guid("10000000-0000-0000-0000-000000000025"), "view", 5, true, "security.permissions.node_tree.main.view", 5, new Guid("10000000-0000-0000-0000-000000000024"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000026"), "create", 5, true, "security.permissions.node_tree.main.create", 5, new Guid("10000000-0000-0000-0000-000000000024"), 1, "ایجاد" },
                    { new Guid("10000000-0000-0000-0000-000000000027"), "edit", 5, true, "security.permissions.node_tree.main.edit", 5, new Guid("10000000-0000-0000-0000-000000000024"), 2, "ویرایش" },
                    { new Guid("10000000-0000-0000-0000-000000000028"), "delete", 5, true, "security.permissions.node_tree.main.delete", 5, new Guid("10000000-0000-0000-0000-000000000024"), 3, "حذف" },
                    { new Guid("10000000-0000-0000-0000-000000000032"), "view", 5, true, "security.sessions.my_sessions.main.view", 5, new Guid("10000000-0000-0000-0000-000000000031"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000033"), "revoke", 5, true, "security.sessions.my_sessions.main.revoke", 5, new Guid("10000000-0000-0000-0000-000000000031"), 1, "ابطال" },
                    { new Guid("10000000-0000-0000-0000-000000000037"), "view", 5, true, "security.audit.login_audit.main.view", 5, new Guid("10000000-0000-0000-0000-000000000036"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000038"), "export", 5, true, "security.audit.login_audit.main.export", 5, new Guid("10000000-0000-0000-0000-000000000036"), 1, "خروجی" },
                    { new Guid("10000000-0000-0000-0000-000000000042"), "view", 5, true, "security.settings.security_settings.main.view", 5, new Guid("10000000-0000-0000-0000-000000000041"), 0, "مشاهده" },
                    { new Guid("10000000-0000-0000-0000-000000000043"), "edit", 5, true, "security.settings.security_settings.main.edit", 5, new Guid("10000000-0000-0000-0000-000000000041"), 1, "ویرایش" }
                });

            migrationBuilder.CreateIndex(
                name: "IX_ActionCatalog_Code",
                schema: "security",
                table: "ActionCatalog",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LoginAudit_At",
                schema: "security",
                table: "LoginAudit",
                column: "At");

            migrationBuilder.CreateIndex(
                name: "IX_LoginAudit_UserId",
                schema: "security",
                table: "LoginAudit",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_NodeKind_Code",
                schema: "security",
                table: "NodeKind",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionNode_Key",
                schema: "security",
                table: "PermissionNode",
                column: "Key",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PermissionNode_NodeKindId",
                schema: "security",
                table: "PermissionNode",
                column: "NodeKindId");

            migrationBuilder.CreateIndex(
                name: "IX_PermissionNode_ParentId_Code",
                schema: "security",
                table: "PermissionNode",
                columns: new[] { "ParentId", "Code" },
                unique: true,
                filter: "[ParentId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "UX_PermissionNode_RootCode",
                schema: "security",
                table: "PermissionNode",
                column: "Code",
                unique: true,
                filter: "[ParentId] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_ReplacedByTokenHash",
                schema: "security",
                table: "RefreshToken",
                column: "ReplacedByTokenHash");

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_TokenHash",
                schema: "security",
                table: "RefreshToken",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RefreshToken_UserId_FamilyId",
                schema: "security",
                table: "RefreshToken",
                columns: new[] { "UserId", "FamilyId" });

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                schema: "security",
                table: "Role",
                column: "NormalizedName",
                unique: true,
                filter: "[NormalizedName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_RoleClaim_RoleId",
                schema: "security",
                table: "RoleClaim",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "IX_RolePermission_NodeId",
                schema: "security",
                table: "RolePermission",
                column: "NodeId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                schema: "security",
                table: "User",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                schema: "security",
                table: "User",
                column: "NormalizedUserName",
                unique: true,
                filter: "[NormalizedUserName] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_UserClaim_UserId",
                schema: "security",
                table: "UserClaim",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserLogin_UserId",
                schema: "security",
                table: "UserLogin",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_UserRole_RoleId",
                schema: "security",
                table: "UserRole",
                column: "RoleId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ActionCatalog",
                schema: "security");

            migrationBuilder.DropTable(
                name: "LoginAudit",
                schema: "security");

            migrationBuilder.DropTable(
                name: "RefreshToken",
                schema: "security");

            migrationBuilder.DropTable(
                name: "RoleClaim",
                schema: "security");

            migrationBuilder.DropTable(
                name: "RolePermission",
                schema: "security");

            migrationBuilder.DropTable(
                name: "SecuritySetting",
                schema: "security");

            migrationBuilder.DropTable(
                name: "UserClaim",
                schema: "security");

            migrationBuilder.DropTable(
                name: "UserLogin",
                schema: "security");

            migrationBuilder.DropTable(
                name: "UserRole",
                schema: "security");

            migrationBuilder.DropTable(
                name: "UserToken",
                schema: "security");

            migrationBuilder.DropTable(
                name: "PermissionNode",
                schema: "security");

            migrationBuilder.DropTable(
                name: "Role",
                schema: "security");

            migrationBuilder.DropTable(
                name: "User",
                schema: "security");

            migrationBuilder.DropTable(
                name: "NodeKind",
                schema: "security");
        }
    }
}
