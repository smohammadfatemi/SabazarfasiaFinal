BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207054451_AddOfficialCorrespondenceRegistryOnCrmParity'
)
BEGIN
    CREATE TABLE [CorrespondenceRecords] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [TrackingNumber] nvarchar(40) NOT NULL,
        [Direction] int NOT NULL,
        [Subject] nvarchar(200) NOT NULL,
        [Counterparty] nvarchar(160) NOT NULL,
        [ExternalReference] nvarchar(100) NULL,
        [Department] nvarchar(100) NULL,
        [Body] nvarchar(max) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [AssignedToUserId] nvarchar(450) NULL,
        [Status] int NOT NULL,
        [Priority] int NOT NULL,
        [IsConfidential] bit NOT NULL,
        [RegisteredAtUtc] datetime2 NOT NULL,
        [DueAtUtc] datetime2 NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CorrespondenceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CorrespondenceRecords_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207054451_AddOfficialCorrespondenceRegistryOnCrmParity'
)
BEGIN
    CREATE INDEX [IX_CorrespondenceRecords_CompanyId_Direction_Status_RegisteredAtUtc] ON [CorrespondenceRecords] ([CompanyId], [Direction], [Status], [RegisteredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207054451_AddOfficialCorrespondenceRegistryOnCrmParity'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CorrespondenceRecords_CompanyId_TrackingNumber] ON [CorrespondenceRecords] ([CompanyId], [TrackingNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207054451_AddOfficialCorrespondenceRegistryOnCrmParity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207054451_AddOfficialCorrespondenceRegistryOnCrmParity', N'10.0.15');
END;

COMMIT;
GO
