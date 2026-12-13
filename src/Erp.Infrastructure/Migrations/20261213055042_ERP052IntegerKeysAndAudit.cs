using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Erp.Infrastructure.Migrations;

/// <summary>ERP-052 approved bootstrap-only reset; InitialSecurity remains immutable.</summary>
public partial class ERP052IntegerKeysAndAudit : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
SELECT [Key], [Value] INTO #ERP052Settings FROM [security].[SecuritySetting];
DECLARE @dropFks nvarchar(max) = N'';
SELECT @dropFks += N'ALTER TABLE ' + QUOTENAME(OBJECT_SCHEMA_NAME(parent_object_id)) + N'.' + QUOTENAME(OBJECT_NAME(parent_object_id)) + N' DROP CONSTRAINT ' + QUOTENAME(name) + N';' FROM sys.foreign_keys WHERE SCHEMA_NAME(schema_id) = N'security';
EXEC sp_executesql @dropFks;
DROP TABLE [security].[UserRole];
DROP TABLE [security].[UserClaim];
DROP TABLE [security].[UserLogin];
DROP TABLE [security].[UserToken];
DROP TABLE [security].[RoleClaim];
DROP TABLE [security].[RolePermission];
DROP TABLE [security].[RefreshToken];
DROP TABLE [security].[LoginAudit];
DROP TABLE [security].[PermissionNode];
DROP TABLE [security].[NodeKind];
DROP TABLE [security].[ActionCatalog];
DROP TABLE [security].[SecuritySetting];
DROP TABLE [security].[Role];
DROP TABLE [security].[User];
""");

        migrationBuilder.Sql("""
IF SCHEMA_ID(N'security') IS NULL EXEC(N'CREATE SCHEMA [security];');
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[User] (
    [Id] int NOT NULL IDENTITY,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    [DisplayName] nvarchar(256) NOT NULL,
    [IsActive] bit NOT NULL,
    [MustChangePassword] bit NOT NULL,
    [UserName] nvarchar(256) NULL,
    [NormalizedUserName] nvarchar(256) NULL,
    [Email] nvarchar(256) NULL,
    [NormalizedEmail] nvarchar(256) NULL,
    [EmailConfirmed] bit NOT NULL,
    [PasswordHash] nvarchar(max) NULL,
    [SecurityStamp] nvarchar(max) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    [PhoneNumber] nvarchar(max) NULL,
    [PhoneNumberConfirmed] bit NOT NULL,
    [TwoFactorEnabled] bit NOT NULL,
    [LockoutEnd] datetimeoffset NULL,
    [LockoutEnabled] bit NOT NULL,
    [AccessFailedCount] int NOT NULL,
    CONSTRAINT [PK_User] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_User_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_User_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_User_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[ActionCatalog] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(64) NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [SortOrder] int NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_ActionCatalog] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_ActionCatalog_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ActionCatalog_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_ActionCatalog_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[LoginAudit] (
    [Id] int NOT NULL IDENTITY,
    [UserName] nvarchar(256) NOT NULL,
    [UserId] int NULL,
    [Succeeded] bit NOT NULL,
    [Reason] nvarchar(256) NULL,
    [Ip] nvarchar(64) NULL,
    [UserAgent] nvarchar(1024) NULL,
    [At] datetimeoffset NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_LoginAudit] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_LoginAudit_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LoginAudit_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LoginAudit_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_LoginAudit_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[NodeKind] (
    [Id] int NOT NULL IDENTITY,
    [Code] nvarchar(30) NOT NULL,
    [Title] nvarchar(100) NOT NULL,
    [Depth] int NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_NodeKind] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_NodeKind_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NodeKind_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_NodeKind_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[RefreshToken] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [FamilyId] uniqueidentifier NOT NULL,
    [TokenHash] nvarchar(128) NOT NULL,
    [DeviceName] nvarchar(256) NULL,
    [UserAgent] nvarchar(1024) NULL,
    [Ip] nvarchar(64) NULL,
    [ExpiresAt] datetimeoffset NOT NULL,
    [AbsoluteExpiresAt] datetimeoffset NOT NULL,
    [RevokedAt] datetimeoffset NULL,
    [ReplacedByTokenId] int NULL,
    [ReplacedByTokenHash] nvarchar(128) NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_RefreshToken] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RefreshToken_RefreshToken_ReplacedByTokenId] FOREIGN KEY ([ReplacedByTokenId]) REFERENCES [security].[RefreshToken] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RefreshToken_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RefreshToken_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RefreshToken_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RefreshToken_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[Role] (
    [Id] int NOT NULL IDENTITY,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    [Description] nvarchar(1000) NULL,
    [Name] nvarchar(256) NULL,
    [NormalizedName] nvarchar(256) NULL,
    [ConcurrencyStamp] nvarchar(max) NULL,
    CONSTRAINT [PK_Role] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_Role_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Role_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_Role_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[SecuritySetting] (
    [Id] int NOT NULL IDENTITY,
    [Key] nvarchar(100) NOT NULL,
    [Value] nvarchar(1000) NOT NULL,
    [Title] nvarchar(256) NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_SecuritySetting] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_SecuritySetting_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SecuritySetting_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_SecuritySetting_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[UserClaim] (
    [Id] int NOT NULL IDENTITY,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    [UserId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_UserClaim] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserClaim_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserClaim_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserClaim_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserClaim_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE CASCADE
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[UserLogin] (
    [LoginProvider] nvarchar(450) NOT NULL,
    [ProviderKey] nvarchar(450) NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    [ProviderDisplayName] nvarchar(max) NULL,
    [UserId] int NOT NULL,
    CONSTRAINT [PK_UserLogin] PRIMARY KEY ([LoginProvider], [ProviderKey]),
    CONSTRAINT [FK_UserLogin_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserLogin_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserLogin_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserLogin_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE CASCADE
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[UserToken] (
    [UserId] int NOT NULL,
    [LoginProvider] nvarchar(450) NOT NULL,
    [Name] nvarchar(450) NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    [Value] nvarchar(max) NULL,
    CONSTRAINT [PK_UserToken] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
    CONSTRAINT [FK_UserToken_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserToken_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserToken_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserToken_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE CASCADE
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[PermissionNode] (
    [Id] int NOT NULL IDENTITY,
    [ParentId] int NULL,
    [NodeKindId] int NOT NULL,
    [Code] nvarchar(100) NOT NULL,
    [Title] nvarchar(256) NOT NULL,
    [SortOrder] int NOT NULL,
    [IsActive] bit NOT NULL,
    [Key] nvarchar(400) NOT NULL,
    [Depth] int NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_PermissionNode] PRIMARY KEY ([Id]),
    CONSTRAINT [CK_PermissionNode_Code] CHECK (LEN([Code]) > 0 AND [Code] COLLATE Latin1_General_100_BIN2 NOT LIKE '%[^a-z0-9_]%'),
    CONSTRAINT [CK_PermissionNode_Depth] CHECK ([Depth] BETWEEN 1 AND 5 AND [NodeKindId] = [Depth] AND (([Depth] = 1 AND [ParentId] IS NULL) OR ([Depth] > 1 AND [ParentId] IS NOT NULL))),
    CONSTRAINT [FK_PermissionNode_NodeKind_NodeKindId] FOREIGN KEY ([NodeKindId]) REFERENCES [security].[NodeKind] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PermissionNode_PermissionNode_ParentId] FOREIGN KEY ([ParentId]) REFERENCES [security].[PermissionNode] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PermissionNode_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PermissionNode_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_PermissionNode_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[RoleClaim] (
    [Id] int NOT NULL IDENTITY,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    [RoleId] int NOT NULL,
    [ClaimType] nvarchar(max) NULL,
    [ClaimValue] nvarchar(max) NULL,
    CONSTRAINT [PK_RoleClaim] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RoleClaim_Role_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [security].[Role] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_RoleClaim_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RoleClaim_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RoleClaim_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[UserRole] (
    [UserId] int NOT NULL,
    [RoleId] int NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_UserRole] PRIMARY KEY ([UserId], [RoleId]),
    CONSTRAINT [FK_UserRole_Role_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [security].[Role] ([Id]) ON DELETE CASCADE,
    CONSTRAINT [FK_UserRole_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserRole_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserRole_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserRole_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE CASCADE
);
""");

        migrationBuilder.Sql("""
CREATE TABLE [security].[RolePermission] (
    [Id] int NOT NULL IDENTITY,
    [RoleId] int NOT NULL,
    [NodeId] int NOT NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_RolePermission] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_RolePermission_PermissionNode_NodeId] FOREIGN KEY ([NodeId]) REFERENCES [security].[PermissionNode] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RolePermission_Role_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [security].[Role] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RolePermission_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RolePermission_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_RolePermission_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'SortOrder', N'Title') AND [object_id] = OBJECT_ID(N'[security].[ActionCatalog]'))
    SET IDENTITY_INSERT [security].[ActionCatalog] ON;
INSERT INTO [security].[ActionCatalog] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [ModifiedAt], [ModifiedBy], [SortOrder], [Title])
VALUES (1, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 1, N'مشاهده'),
(2, N'create', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 2, N'ایجاد'),
(3, N'edit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 3, N'ویرایش'),
(4, N'delete', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 4, N'حذف'),
(5, N'export', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 5, N'خروجی'),
(6, N'print', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 6, N'چاپ'),
(7, N'approve', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 7, N'تأیید'),
(8, N'reject', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 8, N'رد'),
(9, N'assign', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 9, N'تخصیص'),
(10, N'reset_password', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 10, N'بازنشانی رمز'),
(11, N'toggle_active', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 11, N'فعال/غیرفعال'),
(12, N'revoke', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 12, N'ابطال');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'SortOrder', N'Title') AND [object_id] = OBJECT_ID(N'[security].[ActionCatalog]'))
    SET IDENTITY_INSERT [security].[ActionCatalog] OFF;
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Depth', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[security].[NodeKind]'))
    SET IDENTITY_INSERT [security].[NodeKind] ON;
INSERT INTO [security].[NodeKind] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [Depth], [ModifiedAt], [ModifiedBy], [Title])
VALUES (1, N'module', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 1, NULL, NULL, N'ماژول'),
(2, N'sub_module', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, NULL, NULL, N'زیرماژول'),
(3, N'page', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, NULL, NULL, N'صفحه'),
(4, N'page_content', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, NULL, NULL, N'محتوا'),
(5, N'action', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, NULL, NULL, N'عملیات');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Depth', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[security].[NodeKind]'))
    SET IDENTITY_INSERT [security].[NodeKind] OFF;
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ConcurrencyStamp', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Description', N'ModifiedAt', N'ModifiedBy', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[security].[Role]'))
    SET IDENTITY_INSERT [security].[Role] ON;
INSERT INTO [security].[Role] ([Id], [ConcurrencyStamp], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [Description], [ModifiedAt], [ModifiedBy], [Name], [NormalizedName])
VALUES (1, N'initial-administrator-role', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'مدیر امنیت', NULL, NULL, N'administrator', N'ADMINISTRATOR');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'ConcurrencyStamp', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Description', N'ModifiedAt', N'ModifiedBy', N'Name', N'NormalizedName') AND [object_id] = OBJECT_ID(N'[security].[Role]'))
    SET IDENTITY_INSERT [security].[Role] OFF;
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Key', N'ModifiedAt', N'ModifiedBy', N'Title', N'Value') AND [object_id] = OBJECT_ID(N'[security].[SecuritySetting]'))
    SET IDENTITY_INSERT [security].[SecuritySetting] ON;
INSERT INTO [security].[SecuritySetting] ([Id], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [Key], [ModifiedAt], [ModifiedBy], [Title], [Value])
VALUES (1, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'AccessTokenMinutes', NULL, NULL, N'عمر توکن دسترسی (دقیقه)', N'15'),
(2, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'RefreshSlidingHours', NULL, NULL, N'عمر لغزان refresh (ساعت)', N'8'),
(3, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'RefreshAbsoluteDays', NULL, NULL, N'عمر مطلق refresh (روز)', N'7'),
(4, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'LockoutAttempts', NULL, NULL, N'تعداد تلاش ناموفق تا قفل', N'5'),
(5, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'LockoutMinutes', NULL, NULL, N'مدت قفل حساب (دقیقه)', N'15'),
(6, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'IdleTimeoutMinutes', NULL, NULL, N'مهلت بی‌کاری (دقیقه)', N'30'),
(7, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'PasswordMinLength', NULL, NULL, N'حداقل طول رمز', N'8'),
(8, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, N'PermissionVersion', NULL, NULL, N'نسخهٔ مجوزها', N'1');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Key', N'ModifiedAt', N'ModifiedBy', N'Title', N'Value') AND [object_id] = OBJECT_ID(N'[security].[SecuritySetting]'))
    SET IDENTITY_INSERT [security].[SecuritySetting] OFF;
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Depth', N'IsActive', N'Key', N'ModifiedAt', N'ModifiedBy', N'NodeKindId', N'ParentId', N'SortOrder', N'Title') AND [object_id] = OBJECT_ID(N'[security].[PermissionNode]'))
    SET IDENTITY_INSERT [security].[PermissionNode] ON;
INSERT INTO [security].[PermissionNode] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [Depth], [IsActive], [Key], [ModifiedAt], [ModifiedBy], [NodeKindId], [ParentId], [SortOrder], [Title])
VALUES (1, N'security', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 1, CAST(1 AS bit), N'security', NULL, NULL, 1, NULL, 0, N'امنیت'),
(2, N'users', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, CAST(1 AS bit), N'security.users', NULL, NULL, 2, 1, 0, N'کاربران'),
(11, N'roles', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, CAST(1 AS bit), N'security.roles', NULL, NULL, 2, 1, 1, N'نقش‌ها'),
(22, N'permissions', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, CAST(1 AS bit), N'security.permissions', NULL, NULL, 2, 1, 2, N'مجوزها'),
(29, N'sessions', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, CAST(1 AS bit), N'security.sessions', NULL, NULL, 2, 1, 3, N'نشست‌ها'),
(34, N'audit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, CAST(1 AS bit), N'security.audit', NULL, NULL, 2, 1, 4, N'گزارش ورود'),
(39, N'settings', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 2, CAST(1 AS bit), N'security.settings', NULL, NULL, 2, 1, 5, N'تنظیمات امنیت');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Depth', N'IsActive', N'Key', N'ModifiedAt', N'ModifiedBy', N'NodeKindId', N'ParentId', N'SortOrder', N'Title') AND [object_id] = OBJECT_ID(N'[security].[PermissionNode]'))
    SET IDENTITY_INSERT [security].[PermissionNode] OFF;
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'NodeId', N'RoleId') AND [object_id] = OBJECT_ID(N'[security].[RolePermission]'))
    SET IDENTITY_INSERT [security].[RolePermission] ON;
INSERT INTO [security].[RolePermission] ([Id], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [ModifiedAt], [ModifiedBy], [NodeId], [RoleId])
VALUES (1, '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, NULL, NULL, 1, 1);
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'NodeId', N'RoleId') AND [object_id] = OBJECT_ID(N'[security].[RolePermission]'))
    SET IDENTITY_INSERT [security].[RolePermission] OFF;
""");

        migrationBuilder.Sql("""
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Depth', N'IsActive', N'Key', N'ModifiedAt', N'ModifiedBy', N'NodeKindId', N'ParentId', N'SortOrder', N'Title') AND [object_id] = OBJECT_ID(N'[security].[PermissionNode]'))
    SET IDENTITY_INSERT [security].[PermissionNode] ON;
INSERT INTO [security].[PermissionNode] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [Depth], [IsActive], [Key], [ModifiedAt], [ModifiedBy], [NodeKindId], [ParentId], [SortOrder], [Title])
VALUES (3, N'user_list', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.users.user_list', NULL, NULL, 3, 2, 0, N'فهرست کاربران'),
(12, N'role_list', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.roles.role_list', NULL, NULL, 3, 11, 0, N'فهرست نقش‌ها'),
(18, N'role_permissions', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.roles.role_permissions', NULL, NULL, 3, 11, 1, N'مجوزهای نقش'),
(23, N'node_tree', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.permissions.node_tree', NULL, NULL, 3, 22, 0, N'درخت مجوزها'),
(30, N'my_sessions', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.sessions.my_sessions', NULL, NULL, 3, 29, 0, N'نشست‌های من'),
(35, N'login_audit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.audit.login_audit', NULL, NULL, 3, 34, 0, N'لاگ ورود'),
(40, N'security_settings', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 3, CAST(1 AS bit), N'security.settings.security_settings', NULL, NULL, 3, 39, 0, N'تنظیمات امنیت'),
(4, N'main', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.users.user_list.main', NULL, NULL, 4, 3, 0, N'اصلی'),
(13, N'main', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.roles.role_list.main', NULL, NULL, 4, 12, 0, N'اصلی'),
(19, N'tree', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.roles.role_permissions.tree', NULL, NULL, 4, 18, 0, N'درخت مجوزها'),
(24, N'main', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.permissions.node_tree.main', NULL, NULL, 4, 23, 0, N'اصلی'),
(31, N'main', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.sessions.my_sessions.main', NULL, NULL, 4, 30, 0, N'اصلی'),
(36, N'main', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.audit.login_audit.main', NULL, NULL, 4, 35, 0, N'اصلی'),
(41, N'main', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 4, CAST(1 AS bit), N'security.settings.security_settings.main', NULL, NULL, 4, 40, 0, N'اصلی'),
(5, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.users.user_list.main.view', NULL, NULL, 5, 4, 0, N'مشاهده'),
(6, N'create', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.users.user_list.main.create', NULL, NULL, 5, 4, 1, N'ایجاد'),
(7, N'edit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.users.user_list.main.edit', NULL, NULL, 5, 4, 2, N'ویرایش'),
(8, N'delete', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.users.user_list.main.delete', NULL, NULL, 5, 4, 3, N'حذف'),
(9, N'reset_password', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.users.user_list.main.reset_password', NULL, NULL, 5, 4, 4, N'بازنشانی رمز'),
(10, N'toggle_active', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.users.user_list.main.toggle_active', NULL, NULL, 5, 4, 5, N'فعال/غیرفعال'),
(14, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.roles.role_list.main.view', NULL, NULL, 5, 13, 0, N'مشاهده'),
(15, N'create', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.roles.role_list.main.create', NULL, NULL, 5, 13, 1, N'ایجاد'),
(16, N'edit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.roles.role_list.main.edit', NULL, NULL, 5, 13, 2, N'ویرایش'),
(17, N'delete', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.roles.role_list.main.delete', NULL, NULL, 5, 13, 3, N'حذف'),
(20, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.roles.role_permissions.tree.view', NULL, NULL, 5, 19, 0, N'مشاهده'),
(21, N'edit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.roles.role_permissions.tree.edit', NULL, NULL, 5, 19, 1, N'ویرایش'),
(25, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.permissions.node_tree.main.view', NULL, NULL, 5, 24, 0, N'مشاهده'),
(26, N'create', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.permissions.node_tree.main.create', NULL, NULL, 5, 24, 1, N'ایجاد'),
(27, N'edit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.permissions.node_tree.main.edit', NULL, NULL, 5, 24, 2, N'ویرایش'),
(28, N'delete', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.permissions.node_tree.main.delete', NULL, NULL, 5, 24, 3, N'حذف'),
(32, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.sessions.my_sessions.main.view', NULL, NULL, 5, 31, 0, N'مشاهده'),
(33, N'revoke', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.sessions.my_sessions.main.revoke', NULL, NULL, 5, 31, 1, N'ابطال'),
(37, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.audit.login_audit.main.view', NULL, NULL, 5, 36, 0, N'مشاهده'),
(38, N'export', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.audit.login_audit.main.export', NULL, NULL, 5, 36, 1, N'خروجی'),
(42, N'view', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.settings.security_settings.main.view', NULL, NULL, 5, 41, 0, N'مشاهده'),
(43, N'edit', '0001-01-01T00:00:00.0000000Z', NULL, NULL, NULL, 5, CAST(1 AS bit), N'security.settings.security_settings.main.edit', NULL, NULL, 5, 41, 1, N'ویرایش');
IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'Depth', N'IsActive', N'Key', N'ModifiedAt', N'ModifiedBy', N'NodeKindId', N'ParentId', N'SortOrder', N'Title') AND [object_id] = OBJECT_ID(N'[security].[PermissionNode]'))
    SET IDENTITY_INSERT [security].[PermissionNode] OFF;
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_ActionCatalog_Code] ON [security].[ActionCatalog] ([Code]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_ActionCatalog_CreatedBy] ON [security].[ActionCatalog] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_ActionCatalog_DeletedBy] ON [security].[ActionCatalog] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_ActionCatalog_ModifiedBy] ON [security].[ActionCatalog] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_LoginAudit_At] ON [security].[LoginAudit] ([At]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_LoginAudit_CreatedBy] ON [security].[LoginAudit] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_LoginAudit_DeletedBy] ON [security].[LoginAudit] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_LoginAudit_ModifiedBy] ON [security].[LoginAudit] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_LoginAudit_UserId] ON [security].[LoginAudit] ([UserId]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_NodeKind_Code] ON [security].[NodeKind] ([Code]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_NodeKind_CreatedBy] ON [security].[NodeKind] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_NodeKind_DeletedBy] ON [security].[NodeKind] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_NodeKind_ModifiedBy] ON [security].[NodeKind] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_PermissionNode_CreatedBy] ON [security].[PermissionNode] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_PermissionNode_DeletedBy] ON [security].[PermissionNode] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_PermissionNode_Key] ON [security].[PermissionNode] ([Key]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_PermissionNode_ModifiedBy] ON [security].[PermissionNode] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_PermissionNode_NodeKindId] ON [security].[PermissionNode] ([NodeKindId]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_PermissionNode_ParentId_Code] ON [security].[PermissionNode] ([ParentId], [Code]) WHERE [ParentId] IS NOT NULL;
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [UX_PermissionNode_RootCode] ON [security].[PermissionNode] ([Code]) WHERE [ParentId] IS NULL;
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RefreshToken_CreatedBy] ON [security].[RefreshToken] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RefreshToken_DeletedBy] ON [security].[RefreshToken] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RefreshToken_ModifiedBy] ON [security].[RefreshToken] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RefreshToken_ReplacedByTokenId] ON [security].[RefreshToken] ([ReplacedByTokenId]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_RefreshToken_TokenHash] ON [security].[RefreshToken] ([TokenHash]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RefreshToken_UserId_FamilyId] ON [security].[RefreshToken] ([UserId], [FamilyId]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_Role_CreatedBy] ON [security].[Role] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_Role_DeletedBy] ON [security].[Role] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_Role_ModifiedBy] ON [security].[Role] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [RoleNameIndex] ON [security].[Role] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RoleClaim_CreatedBy] ON [security].[RoleClaim] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RoleClaim_DeletedBy] ON [security].[RoleClaim] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RoleClaim_ModifiedBy] ON [security].[RoleClaim] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RoleClaim_RoleId] ON [security].[RoleClaim] ([RoleId]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RolePermission_CreatedBy] ON [security].[RolePermission] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RolePermission_DeletedBy] ON [security].[RolePermission] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RolePermission_ModifiedBy] ON [security].[RolePermission] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_RolePermission_NodeId] ON [security].[RolePermission] ([NodeId]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_RolePermission_RoleId_NodeId] ON [security].[RolePermission] ([RoleId], [NodeId]) WHERE [DeletedAt] IS NULL;
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_SecuritySetting_CreatedBy] ON [security].[SecuritySetting] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_SecuritySetting_DeletedBy] ON [security].[SecuritySetting] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [IX_SecuritySetting_Key] ON [security].[SecuritySetting] ([Key]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_SecuritySetting_ModifiedBy] ON [security].[SecuritySetting] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [EmailIndex] ON [security].[User] ([NormalizedEmail]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_User_CreatedBy] ON [security].[User] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_User_DeletedBy] ON [security].[User] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_User_ModifiedBy] ON [security].[User] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE UNIQUE INDEX [UserNameIndex] ON [security].[User] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserClaim_CreatedBy] ON [security].[UserClaim] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserClaim_DeletedBy] ON [security].[UserClaim] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserClaim_ModifiedBy] ON [security].[UserClaim] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserClaim_UserId] ON [security].[UserClaim] ([UserId]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserLogin_CreatedBy] ON [security].[UserLogin] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserLogin_DeletedBy] ON [security].[UserLogin] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserLogin_ModifiedBy] ON [security].[UserLogin] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserLogin_UserId] ON [security].[UserLogin] ([UserId]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserRole_CreatedBy] ON [security].[UserRole] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserRole_DeletedBy] ON [security].[UserRole] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserRole_ModifiedBy] ON [security].[UserRole] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserRole_RoleId] ON [security].[UserRole] ([RoleId]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserToken_CreatedBy] ON [security].[UserToken] ([CreatedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserToken_DeletedBy] ON [security].[UserToken] ([DeletedBy]);
""");

        migrationBuilder.Sql("""
CREATE INDEX [IX_UserToken_ModifiedBy] ON [security].[UserToken] ([ModifiedBy]);
""");

        migrationBuilder.Sql("""
UPDATE target SET target.[Value] = original.[Value] FROM [security].[SecuritySetting] target JOIN #ERP052Settings original ON target.[Key] = original.[Key]; DROP TABLE #ERP052Settings;
""");

    }

    protected override void Down(MigrationBuilder migrationBuilder) => throw new NotSupportedException(
        "ERP-052 is destructive by approval; restore a backup instead of synthesizing prior GUID identities.");
}