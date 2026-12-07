IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [ActivityLogs] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [UserId] nvarchar(max) NOT NULL,
        [ActionKey] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [EntityType] nvarchar(max) NULL,
        [EntityId] nvarchar(max) NULL,
        [OccurredAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ActivityLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [DisplayName] nvarchar(max) NOT NULL,
        [Department] nvarchar(max) NOT NULL,
        [ProfilePhotoPath] nvarchar(max) NULL,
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
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [Companies] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [Code] nvarchar(450) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_Companies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [CompanyModuleSettings] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ModuleKey] nvarchar(450) NOT NULL,
        [Enabled] bit NOT NULL,
        CONSTRAINT [PK_CompanyModuleSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [DirectMessages] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SenderId] nvarchar(450) NOT NULL,
        [RecipientId] nvarchar(450) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [SentAt] datetime2 NOT NULL,
        [ReadAt] datetime2 NULL,
        CONSTRAINT [PK_DirectMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_DirectMessages_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [UserId] nvarchar(max) NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [Link] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ReadAt] datetime2 NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [PortalModules] (
        [Id] int NOT NULL IDENTITY,
        [ModuleKey] nvarchar(max) NOT NULL,
        [PersianTitle] nvarchar(max) NOT NULL,
        [Enabled] bit NOT NULL,
        CONSTRAINT [PK_PortalModules] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [Projects] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Summary] nvarchar(max) NOT NULL,
        [OwnerId] nvarchar(max) NOT NULL,
        [DateStart] datetime2 NOT NULL,
        [DateEnd] datetime2 NULL,
        [ProgressPercent] int NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Projects] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Projects_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [ServiceRequests] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [TicketCode] nvarchar(max) NOT NULL,
        [RequesterId] nvarchar(max) NOT NULL,
        [Category] nvarchar(max) NOT NULL,
        [Subject] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Department] nvarchar(max) NOT NULL,
        [DeviceOrAsset] nvarchar(max) NOT NULL,
        [Priority] int NOT NULL,
        [Status] int NOT NULL,
        [AssignedTechnicianId] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [ClosedAt] datetime2 NULL,
        CONSTRAINT [PK_ServiceRequests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [CompanyMemberships] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [CompanyId] int NOT NULL,
        [Role] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_CompanyMemberships] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CompanyMemberships_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [MessageAttachments] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [MessageId] int NOT NULL,
        [StoredName] nvarchar(max) NOT NULL,
        [OriginalName] nvarchar(max) NOT NULL,
        [ContentType] nvarchar(max) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        CONSTRAINT [PK_MessageAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MessageAttachments_DirectMessages_CompanyId_MessageId] FOREIGN KEY ([CompanyId], [MessageId]) REFERENCES [DirectMessages] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [ProjectMembers] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [AddedByUserId] nvarchar(max) NOT NULL,
        [AddedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_ProjectMembers] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectMembers_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE TABLE [ProjectTasks] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [AssigneeId] nvarchar(max) NOT NULL,
        [DueAt] datetime2 NULL,
        [Status] nvarchar(max) NOT NULL,
        [Priority] int NOT NULL,
        CONSTRAINT [PK_ProjectTasks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectTasks_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Companies_Code] ON [Companies] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_CompanyMemberships_CompanyId] ON [CompanyMemberships] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CompanyMemberships_UserId_CompanyId] ON [CompanyMemberships] ([UserId], [CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CompanyModuleSettings_CompanyId_ModuleKey] ON [CompanyModuleSettings] ([CompanyId], [ModuleKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_DirectMessages_CompanyId_SenderId_RecipientId_SentAt] ON [DirectMessages] ([CompanyId], [SenderId], [RecipientId], [SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_MessageAttachments_CompanyId_MessageId] ON [MessageAttachments] ([CompanyId], [MessageId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProjectMembers_CompanyId_ProjectId_UserId] ON [ProjectMembers] ([CompanyId], [ProjectId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_ProjectTasks_CompanyId_ProjectId] ON [ProjectTasks] ([CompanyId], [ProjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130084651_InitialPortal', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201102209_AlignCrmModelSnapshot'
)
BEGIN

    IF OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
       AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') IS NOT NULL
       AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') <> 900
    BEGIN
        IF EXISTS (SELECT 1 FROM [dbo].[CrmCustomers] WHERE LEN([Name]) > 450)
            THROW 51000, 'CrmCustomers.Name contains values longer than 450 characters; clean the data before applying this migration.', 1;

        ALTER TABLE [dbo].[CrmCustomers] ALTER COLUMN [Name] nvarchar(450) NOT NULL;
    END;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201102209_AlignCrmModelSnapshot'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201102209_AlignCrmModelSnapshot', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201110500_AddVoipCalls'
)
BEGIN
    CREATE TABLE [VoipCalls] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Provider] nvarchar(40) NOT NULL,
        [ExternalCallId] nvarchar(128) NOT NULL,
        [CustomerId] int NULL,
        [CallerNumber] nvarchar(max) NOT NULL,
        [CallerNumberNormalized] nvarchar(32) NOT NULL,
        [CalledNumber] nvarchar(max) NOT NULL,
        [CalledNumberNormalized] nvarchar(32) NOT NULL,
        [Extension] nvarchar(32) NULL,
        [Direction] nvarchar(16) NOT NULL,
        [Disposition] nvarchar(32) NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [AnsweredAtUtc] datetime2 NULL,
        [EndedAtUtc] datetime2 NULL,
        [DurationSeconds] int NOT NULL,
        [RecordingReference] nvarchar(512) NULL,
        [ImportedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_VoipCalls] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201110500_AddVoipCalls'
)
BEGIN
    CREATE INDEX [IX_VoipCalls_CompanyId_CustomerId_StartedAtUtc] ON [VoipCalls] ([CompanyId], [CustomerId], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201110500_AddVoipCalls'
)
BEGIN
    CREATE UNIQUE INDEX [IX_VoipCalls_CompanyId_Provider_ExternalCallId] ON [VoipCalls] ([CompanyId], [Provider], [ExternalCallId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201110500_AddVoipCalls'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201110500_AddVoipCalls', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201121500_AddCrmCustomersAndActivities'
)
BEGIN
    CREATE TABLE [CrmCustomers] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Organization] nvarchar(max) NOT NULL,
        [Phone] nvarchar(max) NOT NULL,
        [Email] nvarchar(max) NOT NULL,
        [OwnerUserId] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [NextFollowUpAt] datetime2 NULL,
        [Notes] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmCustomers] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmCustomers_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201121500_AddCrmCustomersAndActivities'
)
BEGIN
    CREATE TABLE [CrmActivities] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [UserId] nvarchar(max) NOT NULL,
        [ActivityType] nvarchar(max) NOT NULL,
        [Summary] nvarchar(max) NOT NULL,
        [OccurredAt] datetime2 NOT NULL,
        [NextFollowUpAt] datetime2 NULL,
        CONSTRAINT [PK_CrmActivities] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201121500_AddCrmCustomersAndActivities'
)
BEGIN
    CREATE INDEX [IX_CrmCustomers_CompanyId_Name] ON [CrmCustomers] ([CompanyId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201121500_AddCrmCustomersAndActivities'
)
BEGIN
    CREATE INDEX [IX_CrmCustomers_CompanyId_NextFollowUpAt] ON [CrmCustomers] ([CompanyId], [NextFollowUpAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201121500_AddCrmCustomersAndActivities'
)
BEGIN
    CREATE INDEX [IX_CrmActivities_CompanyId_CustomerId_OccurredAt] ON [CrmActivities] ([CompanyId], [CustomerId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261201121500_AddCrmCustomersAndActivities'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261201121500_AddCrmCustomersAndActivities', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202100000_AddCrmPriceRequests'
)
BEGIN
    CREATE TABLE [CrmPriceRequests] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [TrackingCode] nvarchar(40) NOT NULL,
        [CustomerId] int NOT NULL,
        [OwnerUserId] nvarchar(max) NOT NULL,
        [CreatedByUserId] nvarchar(max) NOT NULL,
        [Subject] nvarchar(160) NOT NULL,
        [Description] nvarchar(max) NOT NULL,
        [Amount] decimal(18,2) NULL,
        [CurrencyCode] nvarchar(3) NULL,
        [Status] int NOT NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [QuotedAtUtc] datetime2 NULL,
        [ValidUntilUtc] datetime2 NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [InternalNotes] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_CrmPriceRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmPriceRequests_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmPriceRequests_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202100000_AddCrmPriceRequests'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CrmPriceRequests_CompanyId_TrackingCode] ON [CrmPriceRequests] ([CompanyId], [TrackingCode]) WHERE [CompanyId] IS NOT NULL AND [TrackingCode] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202100000_AddCrmPriceRequests'
)
BEGIN
    CREATE INDEX [IX_CrmPriceRequests_CompanyId_CustomerId_RequestedAtUtc] ON [CrmPriceRequests] ([CompanyId], [CustomerId], [RequestedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202100000_AddCrmPriceRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202100000_AddCrmPriceRequests', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202120000_AddVoipExtensionToMemberships'
)
BEGIN
    ALTER TABLE [CompanyMemberships] ADD [VoipExtension] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202120000_AddVoipExtensionToMemberships'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CompanyMemberships_CompanyId_VoipExtension] ON [CompanyMemberships] ([CompanyId], [VoipExtension]) WHERE [VoipExtension] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202120000_AddVoipExtensionToMemberships'
)
BEGIN
    DROP INDEX [IX_CompanyMemberships_CompanyId] ON [CompanyMemberships];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202120000_AddVoipExtensionToMemberships'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202120000_AddVoipExtensionToMemberships', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202130000_RepairCrmMigrationOrder'
)
BEGIN

    IF OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
       AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') IS NOT NULL
       AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') <> 900
    BEGIN
        IF EXISTS (SELECT 1 FROM [dbo].[CrmCustomers] WHERE LEN([Name]) > 450)
            THROW 51000, 'CrmCustomers.Name contains values longer than 450 characters; clean the data before applying this migration.', 1;

        ALTER TABLE [dbo].[CrmCustomers] ALTER COLUMN [Name] nvarchar(450) NOT NULL;
    END;

    IF OBJECT_ID(N'dbo.VoipCalls', N'U') IS NOT NULL
       AND OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
       AND NOT EXISTS (
           SELECT 1
           FROM sys.foreign_keys
           WHERE name = N'FK_VoipCalls_CrmCustomers_CompanyId_CustomerId'
             AND parent_object_id = OBJECT_ID(N'dbo.VoipCalls'))
    BEGIN
        ALTER TABLE [dbo].[VoipCalls] WITH CHECK
            ADD CONSTRAINT [FK_VoipCalls_CrmCustomers_CompanyId_CustomerId]
            FOREIGN KEY ([CompanyId], [CustomerId])
            REFERENCES [dbo].[CrmCustomers] ([CompanyId], [Id])
            ON DELETE NO ACTION;

        ALTER TABLE [dbo].[VoipCalls]
            CHECK CONSTRAINT [FK_VoipCalls_CrmCustomers_CompanyId_CustomerId];
    END;

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261202130000_RepairCrmMigrationOrder'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261202130000_RepairCrmMigrationOrder', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203100000_AddCrmTargetGroups'
)
BEGIN
    CREATE TABLE [CrmTargetGroups] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [CriteriaJson] nvarchar(2000) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmTargetGroups] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmTargetGroups_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203100000_AddCrmTargetGroups'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CrmTargetGroups_CompanyId_Name] ON [CrmTargetGroups] ([CompanyId], [Name]) WHERE [CompanyId] IS NOT NULL AND [Name] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261203100000_AddCrmTargetGroups'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261203100000_AddCrmTargetGroups', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205130000_AddCrmActivityTenantForeignKey'
)
BEGIN
    IF EXISTS
    (
        SELECT 1
        FROM [CrmActivities] AS activity
        LEFT JOIN [CrmCustomers] AS customer
            ON customer.[CompanyId] = activity.[CompanyId]
           AND customer.[Id] = activity.[CustomerId]
        WHERE customer.[Id] IS NULL
    )
        THROW 51000, 'Cannot enforce CRM activity tenant ownership: orphaned or cross-company customer references exist in CrmActivities.', 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205130000_AddCrmActivityTenantForeignKey'
)
BEGIN
    ALTER TABLE [CrmActivities] ADD CONSTRAINT [AK_CrmActivities_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205130000_AddCrmActivityTenantForeignKey'
)
BEGIN
    ALTER TABLE [CrmActivities] ADD CONSTRAINT [FK_CrmActivities_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205130000_AddCrmActivityTenantForeignKey'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205130000_AddCrmActivityTenantForeignKey', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206114418_AddStructuredTicketTransitions'
)
BEGIN
    ALTER TABLE [ActivityLogs] ADD [NewValue] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206114418_AddStructuredTicketTransitions'
)
BEGIN
    ALTER TABLE [ActivityLogs] ADD [PreviousValue] nvarchar(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206114418_AddStructuredTicketTransitions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206114418_AddStructuredTicketTransitions', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE TABLE [CrmCampaigns] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [TargetGroupId] int NOT NULL,
        [Name] nvarchar(140) NOT NULL,
        [Channel] int NOT NULL,
        [Status] int NOT NULL,
        [Subject] nvarchar(180) NOT NULL,
        [Message] nvarchar(4000) NOT NULL,
        [Objective] nvarchar(500) NOT NULL,
        [Budget] decimal(18,2) NULL,
        [CurrencyCode] nvarchar(3) NULL,
        [ScheduledAtUtc] datetime2 NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmCampaigns] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmCampaigns_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId] FOREIGN KEY ([CompanyId], [TargetGroupId]) REFERENCES [CrmTargetGroups] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE TABLE [CrmOpportunities] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Description] nvarchar(4000) NOT NULL,
        [Amount] decimal(18,2) NULL,
        [CurrencyCode] nvarchar(3) NULL,
        [ProbabilityPercent] int NOT NULL,
        [Stage] int NOT NULL,
        [ExpectedCloseAtUtc] datetime2 NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [Source] nvarchar(100) NOT NULL,
        [Competitor] nvarchar(160) NOT NULL,
        [LossReason] nvarchar(500) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmOpportunities] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmOpportunities_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE TABLE [Notes] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Body] nvarchar(4000) NOT NULL,
        [ReminderAtUtc] datetime2 NULL,
        [IsCompleted] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Notes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE INDEX [IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc] ON [CrmCampaigns] ([CompanyId], [Status], [ScheduledAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE INDEX [IX_CrmCampaigns_CompanyId_TargetGroupId] ON [CrmCampaigns] ([CompanyId], [TargetGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE INDEX [IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc] ON [CrmOpportunities] ([CompanyId], [CustomerId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE INDEX [IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc] ON [CrmOpportunities] ([CompanyId], [Stage], [ExpectedCloseAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    CREATE INDEX [IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc] ON [Notes] ([CompanyId], [UserId], [IsCompleted], [ReminderAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes', N'10.0.15');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [DocumentNumber] nvarchar(40) NOT NULL,
        [PriceRequestId] int NOT NULL,
        [CustomerId] int NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [ValidUntilUtc] datetime2 NULL,
        [ValidityDays] int NULL,
        [ProductionLeadTimeDays] int NULL,
        [PaymentTerms] nvarchar(2000) NOT NULL,
        [DeliveryTerms] nvarchar(2000) NOT NULL,
        [CommercialNotes] nvarchar(4000) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountTotal] decimal(18,2) NOT NULL,
        [TaxTotal] decimal(18,2) NOT NULL,
        [FeesTotal] decimal(18,2) NOT NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [RevisionNumber] int NOT NULL,
        [SupersedesQuotationId] int NULL,
        [FinalInvoiceReference] nvarchar(160) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmQuotations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmQuotations_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationApprovals] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [ApprovalType] int NOT NULL,
        [Approved] bit NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [Comments] nvarchar(1000) NOT NULL,
        [ActedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmQuotationApprovals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmQuotationApprovals_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationAuditEvents] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [Action] nvarchar(80) NOT NULL,
        [PreviousStatus] nvarchar(40) NULL,
        [NewStatus] nvarchar(40) NULL,
        [RevisionNumber] int NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [Details] nvarchar(2000) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmQuotationAuditEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmQuotationAuditEvents_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [ProductGroup] nvarchar(100) NOT NULL,
        [ProductCodeSnapshot] nvarchar(100) NOT NULL,
        [ProductNameSnapshot] nvarchar(240) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Unit] nvarchar(32) NOT NULL,
        [Quantity] decimal(18,2) NOT NULL,
        [UnitPrice] decimal(18,2) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [FeesAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_CrmQuotationLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmQuotationLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmQuotationLines_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationTechnicalSpecs] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationLineId] int NOT NULL,
        [DisplayOrder] int NOT NULL,
        [Label] nvarchar(120) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [Unit] nvarchar(40) NOT NULL,
        [SourceNote] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_CrmQuotationTechnicalSpecs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmQuotationTechnicalSpecs_CrmQuotationLines_CompanyId_QuotationLineId] FOREIGN KEY ([CompanyId], [QuotationLineId]) REFERENCES [CrmQuotationLines] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotationApprovals_CompanyId_QuotationId] ON [CrmQuotationApprovals] ([CompanyId], [QuotationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotationAuditEvents_CompanyId_QuotationId] ON [CrmQuotationAuditEvents] ([CompanyId], [QuotationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmQuotationLines_CompanyId_QuotationId_LineNumber] ON [CrmQuotationLines] ([CompanyId], [QuotationId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmQuotations_CompanyId_DocumentNumber] ON [CrmQuotations] ([CompanyId], [DocumentNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmQuotations_CompanyId_PriceRequestId_RevisionNumber] ON [CrmQuotations] ([CompanyId], [PriceRequestId], [RevisionNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotationTechnicalSpecs_CompanyId_QuotationLineId] ON [CrmQuotationTechnicalSpecs] ([CompanyId], [QuotationLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132629_AddCrmSalesQuotations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206132629_AddCrmSalesQuotations', N'10.0.15');
END;

COMMIT;
GO

