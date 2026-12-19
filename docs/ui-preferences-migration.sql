IF OBJECT_ID(N'[ui].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'ui') IS NULL EXEC(N'CREATE SCHEMA [ui];');
    CREATE TABLE [ui].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF SCHEMA_ID(N'ui') IS NULL EXEC(N'CREATE SCHEMA [ui];');

CREATE TABLE [ui].[UserGridView] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [GridKey] nvarchar(100) NOT NULL,
    [Name] nvarchar(100) NOT NULL,
    [HiddenColumnsJson] nvarchar(4000) NOT NULL,
    [ColumnOrderJson] nvarchar(4000) NOT NULL,
    [SortProperty] nvarchar(100) NULL,
    [SortDescending] bit NOT NULL,
    [FiltersJson] nvarchar(4000) NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_UserGridView] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserGridView_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserGridView_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserGridView_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserGridView_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);

CREATE TABLE [ui].[UserPinnedRecord] (
    [Id] int NOT NULL IDENTITY,
    [UserId] int NOT NULL,
    [RecordType] nvarchar(50) NOT NULL,
    [RecordId] int NOT NULL,
    [Title] nvarchar(256) NOT NULL,
    [Subtitle] nvarchar(256) NULL,
    [CreatedBy] int NULL,
    [CreatedAt] datetime2 NOT NULL,
    [ModifiedBy] int NULL,
    [ModifiedAt] datetime2 NULL,
    [DeletedBy] int NULL,
    [DeletedAt] datetime2 NULL,
    CONSTRAINT [PK_UserPinnedRecord] PRIMARY KEY ([Id]),
    CONSTRAINT [FK_UserPinnedRecord_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserPinnedRecord_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserPinnedRecord_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
    CONSTRAINT [FK_UserPinnedRecord_User_UserId] FOREIGN KEY ([UserId]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
);

CREATE INDEX [IX_UserGridView_CreatedBy] ON [ui].[UserGridView] ([CreatedBy]);

CREATE INDEX [IX_UserGridView_DeletedBy] ON [ui].[UserGridView] ([DeletedBy]);

CREATE INDEX [IX_UserGridView_ModifiedBy] ON [ui].[UserGridView] ([ModifiedBy]);

CREATE UNIQUE INDEX [IX_UserGridView_UserId_GridKey_Name] ON [ui].[UserGridView] ([UserId], [GridKey], [Name]) WHERE [DeletedAt] IS NULL;

CREATE INDEX [IX_UserPinnedRecord_CreatedBy] ON [ui].[UserPinnedRecord] ([CreatedBy]);

CREATE INDEX [IX_UserPinnedRecord_DeletedBy] ON [ui].[UserPinnedRecord] ([DeletedBy]);

CREATE INDEX [IX_UserPinnedRecord_ModifiedBy] ON [ui].[UserPinnedRecord] ([ModifiedBy]);

CREATE UNIQUE INDEX [IX_UserPinnedRecord_UserId_RecordType_RecordId] ON [ui].[UserPinnedRecord] ([UserId], [RecordType], [RecordId]) WHERE [DeletedAt] IS NULL;

INSERT INTO [ui].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
VALUES (N'20261219065158_CreateUiPreferences', N'10.0.16');

COMMIT;
GO

