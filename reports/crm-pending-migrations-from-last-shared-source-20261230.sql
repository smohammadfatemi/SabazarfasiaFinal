BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    CREATE TABLE [CrmContactGroups] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmContactGroups] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmContactGroups_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    CREATE TABLE [CrmContacts] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [FullName] nvarchar(160) NOT NULL,
        [JobTitle] nvarchar(120) NOT NULL,
        [Department] nvarchar(120) NOT NULL,
        [Phone] nvarchar(40) NOT NULL,
        [Mobile] nvarchar(40) NOT NULL,
        [Email] nvarchar(254) NOT NULL,
        [IsPrimary] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmContacts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmContacts_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmContacts_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    CREATE TABLE [CrmContactGroupMembers] (
        [CompanyId] int NOT NULL,
        [ContactGroupId] int NOT NULL,
        [ContactId] int NOT NULL,
        [AddedByUserId] nvarchar(450) NOT NULL,
        [AddedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmContactGroupMembers] PRIMARY KEY ([CompanyId], [ContactGroupId], [ContactId]),
        CONSTRAINT [FK_CrmContactGroupMembers_CrmContactGroups_CompanyId_ContactGroupId] FOREIGN KEY ([CompanyId], [ContactGroupId]) REFERENCES [CrmContactGroups] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CrmContactGroupMembers_CrmContacts_CompanyId_ContactId] FOREIGN KEY ([CompanyId], [ContactId]) REFERENCES [CrmContacts] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    CREATE INDEX [IX_CrmContactGroupMembers_CompanyId_ContactId] ON [CrmContactGroupMembers] ([CompanyId], [ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmContactGroups_CompanyId_Name] ON [CrmContactGroups] ([CompanyId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    CREATE INDEX [IX_CrmContacts_CompanyId_CustomerId_FullName] ON [CrmContacts] ([CompanyId], [CustomerId], [FullName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229201723_CrmContactsAndGroups'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229201723_CrmContactsAndGroups', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213301_CrmContactCustomerLinks'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[CrmContacts]') AND [c].[name] = N'CustomerId');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [CrmContacts] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [CrmContacts] ALTER COLUMN [CustomerId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213301_CrmContactCustomerLinks'
)
BEGIN
    CREATE TABLE [CrmContactCustomerLinks] (
        [CompanyId] int NOT NULL,
        [ContactId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [IsPrimary] bit NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmContactCustomerLinks] PRIMARY KEY ([CompanyId], [ContactId], [CustomerId]),
        CONSTRAINT [FK_CrmContactCustomerLinks_CrmContacts_CompanyId_ContactId] FOREIGN KEY ([CompanyId], [ContactId]) REFERENCES [CrmContacts] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_CrmContactCustomerLinks_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213301_CrmContactCustomerLinks'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmContactCustomerLinks_CompanyId_CustomerId_ContactId] ON [CrmContactCustomerLinks] ([CompanyId], [CustomerId], [ContactId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213301_CrmContactCustomerLinks'
)
BEGIN
    INSERT INTO dbo.CrmContactCustomerLinks (CompanyId, ContactId, CustomerId, IsPrimary, CreatedByUserId, CreatedAtUtc) SELECT CompanyId, Id, CustomerId, IsPrimary, N'migration', SYSUTCDATETIME() FROM dbo.CrmContacts WHERE CustomerId IS NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213301_CrmContactCustomerLinks'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229213301_CrmContactCustomerLinks', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213627_CrmContactCustomerLinkPrimaryIndex'
)
BEGIN
    DROP INDEX [IX_CrmContactCustomerLinks_CompanyId_CustomerId_ContactId] ON [CrmContactCustomerLinks];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213627_CrmContactCustomerLinkPrimaryIndex'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CrmContactCustomerLinks_CompanyId_ContactId] ON [CrmContactCustomerLinks] ([CompanyId], [ContactId]) WHERE [IsPrimary] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213627_CrmContactCustomerLinkPrimaryIndex'
)
BEGIN
    CREATE INDEX [IX_CrmContactCustomerLinks_CompanyId_CustomerId] ON [CrmContactCustomerLinks] ([CompanyId], [CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261229213627_CrmContactCustomerLinkPrimaryIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261229213627_CrmContactCustomerLinkPrimaryIndex', N'10.0.16');
END;

COMMIT;
GO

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
