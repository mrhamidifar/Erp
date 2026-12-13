IF OBJECT_ID(N'[sales].[__EFMigrationsHistory]') IS NULL
BEGIN
    IF SCHEMA_ID(N'sales') IS NULL EXEC(N'CREATE SCHEMA [sales];');
    CREATE TABLE [sales].[__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    IF SCHEMA_ID(N'sales') IS NULL EXEC(N'CREATE SCHEMA [sales];');
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE TABLE [sales].[OrderStatus] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [CreatedBy] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ModifiedBy] int NULL,
        [ModifiedAt] datetime2 NULL,
        [DeletedBy] int NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_OrderStatus] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderStatus_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderStatus_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_OrderStatus_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE TABLE [sales].[SalesType] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [CreatedBy] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ModifiedBy] int NULL,
        [ModifiedAt] datetime2 NULL,
        [DeletedBy] int NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_SalesType] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SalesType_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesType_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesType_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE TABLE [sales].[Unit] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(50) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [CreatedBy] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ModifiedBy] int NULL,
        [ModifiedAt] datetime2 NULL,
        [DeletedBy] int NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_Unit] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Unit_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Unit_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Unit_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE TABLE [sales].[SalesOrder] (
        [Id] int NOT NULL IDENTITY,
        [OrderNumber] nvarchar(50) NOT NULL,
        [RahkaranProformaId] bigint NULL,
        [CustomerId] bigint NOT NULL,
        [OrderDate] date NOT NULL,
        [SalesTypeId] int NOT NULL,
        [OrderStatusId] int NOT NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedBy] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ModifiedBy] int NULL,
        [ModifiedAt] datetime2 NULL,
        [DeletedBy] int NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_SalesOrder] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SalesOrder_OrderStatus_OrderStatusId] FOREIGN KEY ([OrderStatusId]) REFERENCES [sales].[OrderStatus] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrder_SalesType_SalesTypeId] FOREIGN KEY ([SalesTypeId]) REFERENCES [sales].[SalesType] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrder_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrder_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrder_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE TABLE [sales].[SalesOrderItem] (
        [Id] int NOT NULL IDENTITY,
        [SalesOrderId] int NOT NULL,
        [ProductId] bigint NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UnitId] int NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedBy] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ModifiedBy] int NULL,
        [ModifiedAt] datetime2 NULL,
        [DeletedBy] int NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_SalesOrderItem] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SalesOrderItem_Quantity] CHECK ([Quantity] > 0),
        CONSTRAINT [FK_SalesOrderItem_SalesOrder_SalesOrderId] FOREIGN KEY ([SalesOrderId]) REFERENCES [sales].[SalesOrder] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SalesOrderItem_Unit_UnitId] FOREIGN KEY ([UnitId]) REFERENCES [sales].[Unit] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrderItem_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrderItem_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrderItem_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[sales].[OrderStatus]'))
        SET IDENTITY_INSERT [sales].[OrderStatus] ON;
    EXEC(N'INSERT INTO [sales].[OrderStatus] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [ModifiedAt], [ModifiedBy], [Title])
    VALUES (1, N''registered'', ''2026-01-01T00:00:00.0000000Z'', NULL, NULL, NULL, NULL, NULL, N''ثبت شده'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[sales].[OrderStatus]'))
        SET IDENTITY_INSERT [sales].[OrderStatus] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[sales].[SalesType]'))
        SET IDENTITY_INSERT [sales].[SalesType] ON;
    EXEC(N'INSERT INTO [sales].[SalesType] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [ModifiedAt], [ModifiedBy], [Title])
    VALUES (1, N''standard'', ''2026-01-01T00:00:00.0000000Z'', NULL, NULL, NULL, NULL, NULL, N''عادی'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[sales].[SalesType]'))
        SET IDENTITY_INSERT [sales].[SalesType] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[sales].[Unit]'))
        SET IDENTITY_INSERT [sales].[Unit] ON;
    EXEC(N'INSERT INTO [sales].[Unit] ([Id], [Code], [CreatedAt], [CreatedBy], [DeletedAt], [DeletedBy], [ModifiedAt], [ModifiedBy], [Title])
    VALUES (1, N''piece'', ''2026-01-01T00:00:00.0000000Z'', NULL, NULL, NULL, NULL, NULL, N''عدد'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Code', N'CreatedAt', N'CreatedBy', N'DeletedAt', N'DeletedBy', N'ModifiedAt', N'ModifiedBy', N'Title') AND [object_id] = OBJECT_ID(N'[sales].[Unit]'))
        SET IDENTITY_INSERT [sales].[Unit] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE UNIQUE INDEX [IX_OrderStatus_Code] ON [sales].[OrderStatus] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_OrderStatus_CreatedBy] ON [sales].[OrderStatus] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_OrderStatus_DeletedBy] ON [sales].[OrderStatus] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_OrderStatus_ModifiedBy] ON [sales].[OrderStatus] ([ModifiedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrder_CreatedBy] ON [sales].[SalesOrder] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrder_DeletedBy] ON [sales].[SalesOrder] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrder_ModifiedBy] ON [sales].[SalesOrder] ([ModifiedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesOrder_OrderNumber] ON [sales].[SalesOrder] ([OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrder_OrderStatusId] ON [sales].[SalesOrder] ([OrderStatusId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SalesOrder_RahkaranProformaId] ON [sales].[SalesOrder] ([RahkaranProformaId]) WHERE [RahkaranProformaId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrder_SalesTypeId] ON [sales].[SalesOrder] ([SalesTypeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrderItem_CreatedBy] ON [sales].[SalesOrderItem] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrderItem_DeletedBy] ON [sales].[SalesOrderItem] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrderItem_ModifiedBy] ON [sales].[SalesOrderItem] ([ModifiedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrderItem_SalesOrderId] ON [sales].[SalesOrderItem] ([SalesOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesOrderItem_UnitId] ON [sales].[SalesOrderItem] ([UnitId]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesType_Code] ON [sales].[SalesType] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesType_CreatedBy] ON [sales].[SalesType] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesType_DeletedBy] ON [sales].[SalesType] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_SalesType_ModifiedBy] ON [sales].[SalesType] ([ModifiedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Unit_Code] ON [sales].[Unit] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_Unit_CreatedBy] ON [sales].[Unit] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_Unit_DeletedBy] ON [sales].[Unit] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    CREATE INDEX [IX_Unit_ModifiedBy] ON [sales].[Unit] ([ModifiedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213092518_InitialSales'
)
BEGIN
    INSERT INTO [sales].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213092518_InitialSales', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093645_SalesOrderSnapshots'
)
BEGIN
    ALTER TABLE [sales].[SalesOrderItem] ADD [ProductName] nvarchar(500) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093645_SalesOrderSnapshots'
)
BEGIN
    ALTER TABLE [sales].[SalesOrderItem] ADD [ProductNumber] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093645_SalesOrderSnapshots'
)
BEGIN
    ALTER TABLE [sales].[SalesOrder] ADD [CustomerName] nvarchar(500) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093645_SalesOrderSnapshots'
)
BEGIN
    ALTER TABLE [sales].[SalesOrder] ADD [CustomerNumber] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093645_SalesOrderSnapshots'
)
BEGIN
    INSERT INTO [sales].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213093645_SalesOrderSnapshots', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    ALTER TABLE [sales].[SalesOrderItem] ADD [ItemNumber] varchar(11) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    ALTER TABLE [sales].[SalesOrder] ADD [HeaderProductGroupId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    CREATE TABLE [sales].[SalesOrderYearCounter] (
        [Id] int NOT NULL IDENTITY,
        [PersianYear] int NOT NULL,
        [LastValue] int NOT NULL,
        [CreatedBy] int NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ModifiedBy] int NULL,
        [ModifiedAt] datetime2 NULL,
        [DeletedBy] int NULL,
        [DeletedAt] datetime2 NULL,
        CONSTRAINT [PK_SalesOrderYearCounter] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SalesOrderYearCounter_LastValue] CHECK ([LastValue] >= 0 AND [LastValue] <= 9999),
        CONSTRAINT [FK_SalesOrderYearCounter_User_CreatedBy] FOREIGN KEY ([CreatedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrderYearCounter_User_DeletedBy] FOREIGN KEY ([DeletedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrderYearCounter_User_ModifiedBy] FOREIGN KEY ([ModifiedBy]) REFERENCES [security].[User] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SalesOrderItem_ItemNumber] ON [sales].[SalesOrderItem] ([ItemNumber]) WHERE [ItemNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    CREATE INDEX [IX_SalesOrderYearCounter_CreatedBy] ON [sales].[SalesOrderYearCounter] ([CreatedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    CREATE INDEX [IX_SalesOrderYearCounter_DeletedBy] ON [sales].[SalesOrderYearCounter] ([DeletedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    CREATE INDEX [IX_SalesOrderYearCounter_ModifiedBy] ON [sales].[SalesOrderYearCounter] ([ModifiedBy]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesOrderYearCounter_PersianYear] ON [sales].[SalesOrderYearCounter] ([PersianYear]);
END;

IF NOT EXISTS (
    SELECT * FROM [sales].[__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213122943_SalesHeaderGroupAndYearNumbering'
)
BEGIN
    INSERT INTO [sales].[__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213122943_SalesHeaderGroupAndYearNumbering', N'10.0.16');
END;

COMMIT;
GO
