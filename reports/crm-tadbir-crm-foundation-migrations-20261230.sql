BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE TABLE [CrmExternalMappings] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SourceSystem] nvarchar(40) NOT NULL,
        [SourceEntityType] nvarchar(80) NOT NULL,
        [ExternalPartition] nvarchar(64) NOT NULL,
        [ExternalId] nvarchar(128) NOT NULL,
        [TargetEntityType] nvarchar(80) NOT NULL,
        [TargetEntityId] bigint NOT NULL,
        [ExternalVersion] nvarchar(128) NULL,
        [LastPayloadHash] nvarchar(128) NULL,
        [FirstSeenAtUtc] datetime2 NOT NULL,
        [LastSeenAtUtc] datetime2 NOT NULL,
        [LastSyncedAtUtc] datetime2 NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmExternalMappings] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmExternalMappings_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE TABLE [CrmSyncRuns] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SourceSystem] nvarchar(40) NOT NULL,
        [Direction] nvarchar(16) NOT NULL,
        [Trigger] nvarchar(32) NOT NULL,
        [Status] int NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [FinishedAtUtc] datetime2 NULL,
        [RequestedByUserId] nvarchar(450) NOT NULL,
        [CorrelationId] nvarchar(128) NULL,
        [TotalItems] int NOT NULL,
        [CreatedCount] int NOT NULL,
        [UpdatedCount] int NOT NULL,
        [SkippedCount] int NOT NULL,
        [FailedCount] int NOT NULL,
        [ErrorSummary] nvarchar(2000) NULL,
        CONSTRAINT [PK_CrmSyncRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmSyncRuns_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE TABLE [CrmSyncItems] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SyncRunId] bigint NOT NULL,
        [SourceEntityType] nvarchar(80) NOT NULL,
        [ExternalPartition] nvarchar(64) NOT NULL,
        [ExternalId] nvarchar(128) NOT NULL,
        [TargetEntityType] nvarchar(80) NOT NULL,
        [TargetEntityId] bigint NULL,
        [Operation] nvarchar(24) NOT NULL,
        [Status] int NOT NULL,
        [PayloadHash] nvarchar(128) NULL,
        [ErrorCode] nvarchar(80) NULL,
        [ErrorMessage] nvarchar(2000) NULL,
        [AttemptCount] int NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [FinishedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_CrmSyncItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmSyncItems_CrmSyncRuns_CompanyId_SyncRunId] FOREIGN KEY ([CompanyId], [SyncRunId]) REFERENCES [CrmSyncRuns] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmExternalMappings_CompanyId_SourceSystem_SourceEntityType_ExternalPartition_ExternalId] ON [CrmExternalMappings] ([CompanyId], [SourceSystem], [SourceEntityType], [ExternalPartition], [ExternalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE INDEX [IX_CrmExternalMappings_CompanyId_TargetEntityType_TargetEntityId] ON [CrmExternalMappings] ([CompanyId], [TargetEntityType], [TargetEntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE INDEX [IX_CrmSyncItems_CompanyId_Status_StartedAtUtc] ON [CrmSyncItems] ([CompanyId], [Status], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmSyncItems_CompanyId_SyncRunId_SourceEntityType_ExternalPartition_ExternalId] ON [CrmSyncItems] ([CompanyId], [SyncRunId], [SourceEntityType], [ExternalPartition], [ExternalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    CREATE INDEX [IX_CrmSyncRuns_CompanyId_SourceSystem_Status_StartedAtUtc] ON [CrmSyncRuns] ([CompanyId], [SourceSystem], [Status], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230051839_CrmTadbirSyncFoundation_20261230'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230051839_CrmTadbirSyncFoundation_20261230', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052248_CrmCustomerProfileExtension_20261230'
)
BEGIN
    CREATE TABLE [CrmCustomerProfiles] (
        [CompanyId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [Mobile] nvarchar(255) NOT NULL,
        [Fax] nvarchar(64) NOT NULL,
        [Website] nvarchar(255) NOT NULL,
        [AddressLine1] nvarchar(1024) NOT NULL,
        [AddressLine2] nvarchar(1024) NOT NULL,
        [PostalCode] nvarchar(32) NOT NULL,
        [Country] nvarchar(64) NOT NULL,
        [Province] nvarchar(32) NOT NULL,
        [City] nvarchar(32) NOT NULL,
        [Township] nvarchar(32) NOT NULL,
        [Zone] nvarchar(32) NOT NULL,
        [EconomicCode] nvarchar(64) NOT NULL,
        [RegistrationCode] nvarchar(64) NOT NULL,
        [ManufacturerNumber] nvarchar(64) NOT NULL,
        [CeoEmail] nvarchar(255) NOT NULL,
        [FinanceEmail] nvarchar(255) NOT NULL,
        [SalesEmail] nvarchar(255) NOT NULL,
        [WhatsApp] nvarchar(64) NOT NULL,
        [Telegram] nvarchar(255) NOT NULL,
        [LinkedIn] nvarchar(255) NOT NULL,
        [Facebook] nvarchar(255) NOT NULL,
        [Instagram] nvarchar(255) NOT NULL,
        [TaxMainTypeCode] int NULL,
        [TaxSecondaryTypeCode] int NULL,
        [TaxProvinceCode] nvarchar(8) NOT NULL,
        [TaxTownshipCode] nvarchar(8) NOT NULL,
        [TaxCityCode] nvarchar(8) NOT NULL,
        [TaxValidationCode] nvarchar(64) NOT NULL,
        [TaxBranchCode] nvarchar(10) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmCustomerProfiles] PRIMARY KEY ([CompanyId], [CustomerId]),
        CONSTRAINT [FK_CrmCustomerProfiles_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052248_CrmCustomerProfileExtension_20261230'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230052248_CrmCustomerProfileExtension_20261230', N'10.0.16');
END;

COMMIT;
GO
