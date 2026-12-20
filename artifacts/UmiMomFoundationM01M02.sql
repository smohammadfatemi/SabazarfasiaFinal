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
    VALUES (N'20261130084651_InitialPortal', N'10.0.16');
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
    VALUES (N'20261201102209_AlignCrmModelSnapshot', N'10.0.16');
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
    VALUES (N'20261201110500_AddVoipCalls', N'10.0.16');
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
    VALUES (N'20261201121500_AddCrmCustomersAndActivities', N'10.0.16');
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
    VALUES (N'20261202100000_AddCrmPriceRequests', N'10.0.16');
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
    VALUES (N'20261202120000_AddVoipExtensionToMemberships', N'10.0.16');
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
    VALUES (N'20261202130000_RepairCrmMigrationOrder', N'10.0.16');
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
    VALUES (N'20261203100000_AddCrmTargetGroups', N'10.0.16');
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
    VALUES (N'20261205130000_AddCrmActivityTenantForeignKey', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205160000_AddCrmOpportunities'
)
BEGIN
    IF OBJECT_ID(N'dbo.CrmOpportunities', N'U') IS NULL
    BEGIN
        CREATE TABLE [dbo].[CrmOpportunities] (
            [Id] int IDENTITY(1,1) NOT NULL,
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
            CONSTRAINT [PK_CrmOpportunities] PRIMARY KEY ([Id])
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'AK_CrmOpportunities_CompanyId_Id' AND parent_object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
        ALTER TABLE [dbo].[CrmOpportunities] ADD CONSTRAINT [AK_CrmOpportunities_CompanyId_Id] UNIQUE ([CompanyId], [Id]);

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId' AND parent_object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
        ALTER TABLE [dbo].[CrmOpportunities] ADD CONSTRAINT [FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId]
            FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [dbo].[CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc' AND object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
        CREATE INDEX [IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc] ON [dbo].[CrmOpportunities] ([CompanyId], [Stage], [ExpectedCloseAtUtc]);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
        CREATE INDEX [IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc] ON [dbo].[CrmOpportunities] ([CompanyId], [CustomerId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205160000_AddCrmOpportunities'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205160000_AddCrmOpportunities', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205180000_AddCrmCampaigns'
)
BEGIN
    IF OBJECT_ID(N'dbo.CrmCampaigns', N'U') IS NULL
    BEGIN
        CREATE TABLE [dbo].[CrmCampaigns] (
            [Id] int IDENTITY(1,1) NOT NULL,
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
            CONSTRAINT [PK_CrmCampaigns] PRIMARY KEY ([Id])
        );
    END;

    IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'AK_CrmCampaigns_CompanyId_Id' AND parent_object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
        ALTER TABLE [dbo].[CrmCampaigns] ADD CONSTRAINT [AK_CrmCampaigns_CompanyId_Id] UNIQUE ([CompanyId], [Id]);

    IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId' AND parent_object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
        ALTER TABLE [dbo].[CrmCampaigns] ADD CONSTRAINT [FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId]
            FOREIGN KEY ([CompanyId], [TargetGroupId]) REFERENCES [dbo].[CrmTargetGroups] ([CompanyId], [Id]) ON DELETE NO ACTION;

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc' AND object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
        CREATE INDEX [IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc] ON [dbo].[CrmCampaigns] ([CompanyId], [Status], [ScheduledAtUtc]);

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmCampaigns_CompanyId_TargetGroupId' AND object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
        CREATE INDEX [IX_CrmCampaigns_CompanyId_TargetGroupId] ON [dbo].[CrmCampaigns] ([CompanyId], [TargetGroupId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205180000_AddCrmCampaigns'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205180000_AddCrmCampaigns', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205190000_AddPortalNotes'
)
BEGIN
    IF OBJECT_ID(N'dbo.Notes', N'U') IS NULL
    BEGIN
        CREATE TABLE [dbo].[Notes] (
            [Id] int IDENTITY(1,1) NOT NULL,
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

    IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc' AND object_id = OBJECT_ID(N'dbo.Notes'))
        CREATE INDEX [IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc] ON [dbo].[Notes] ([CompanyId], [UserId], [IsCompleted], [ReminderAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261205190000_AddPortalNotes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261205190000_AddPortalNotes', N'10.0.16');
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
    VALUES (N'20261206114418_AddStructuredTicketTransitions', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206125119_AddServiceRequestMessages'
)
BEGIN
    ALTER TABLE [ServiceRequests] ADD CONSTRAINT [AK_ServiceRequests_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206125119_AddServiceRequestMessages'
)
BEGIN
    CREATE TABLE [ServiceRequestMessages] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ServiceRequestId] int NOT NULL,
        [AuthorUserId] nvarchar(450) NOT NULL,
        [Body] nvarchar(4000) NOT NULL,
        [IsInternal] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ServiceRequestMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ServiceRequestMessages_ServiceRequests_CompanyId_ServiceRequestId] FOREIGN KEY ([CompanyId], [ServiceRequestId]) REFERENCES [ServiceRequests] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206125119_AddServiceRequestMessages'
)
BEGIN
    CREATE INDEX [IX_ServiceRequestMessages_CompanyId_ServiceRequestId_CreatedAtUtc] ON [ServiceRequestMessages] ([CompanyId], [ServiceRequestId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206125119_AddServiceRequestMessages'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206125119_AddServiceRequestMessages', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132509_AddServiceRequestSlaPolicies'
)
BEGIN
    CREATE TABLE [ServiceRequestSlaPolicies] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Priority] int NOT NULL,
        [FirstResponseTargetMinutes] int NOT NULL,
        [ResolutionTargetMinutes] int NOT NULL,
        [IsEnabled] bit NOT NULL,
        [UpdatedByUserId] nvarchar(450) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ServiceRequestSlaPolicies] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132509_AddServiceRequestSlaPolicies'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ServiceRequestSlaPolicies_CompanyId_Priority] ON [ServiceRequestSlaPolicies] ([CompanyId], [Priority]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261206132509_AddServiceRequestSlaPolicies'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261206132509_AddServiceRequestSlaPolicies', N'10.0.16');
END;

COMMIT;
GO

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
    VALUES (N'20261207054451_AddOfficialCorrespondenceRegistryOnCrmParity', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PriceRequestId] int NULL,
        [CustomerId] int NOT NULL,
        [DocumentNumber] nvarchar(40) NOT NULL,
        [RevisionNumber] int NOT NULL,
        [SupersedesQuotationId] int NULL,
        [BuyerContact] nvarchar(160) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [IssueDateUtc] datetime2 NOT NULL,
        [ValidUntilUtc] datetime2 NULL,
        [ProductionLeadTimeDays] int NULL,
        [PaymentTerms] nvarchar(500) NOT NULL,
        [DeliveryTerms] nvarchar(500) NOT NULL,
        [CommercialNotes] nvarchar(4000) NOT NULL,
        [Status] int NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountTotal] decimal(18,2) NOT NULL,
        [TaxTotal] decimal(18,2) NOT NULL,
        [FeesTotal] decimal(18,2) NOT NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CrmQuotations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmQuotations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmQuotations_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CrmQuotations_CrmPriceRequests_CompanyId_PriceRequestId] FOREIGN KEY ([CompanyId], [PriceRequestId]) REFERENCES [CrmPriceRequests] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CrmQuotations_CrmQuotations_CompanyId_SupersedesQuotationId] FOREIGN KEY ([CompanyId], [SupersedesQuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationApprovals] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [ApprovalType] int NOT NULL,
        [Decision] int NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [Comment] nvarchar(1000) NULL,
        CONSTRAINT [PK_CrmQuotationApprovals] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmQuotationApprovals_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationAuditEvents] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [ActionKey] nvarchar(80) NOT NULL,
        [PreviousStatus] int NULL,
        [NewStatus] int NULL,
        [RevisionNumber] int NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [Details] nvarchar(1000) NULL,
        CONSTRAINT [PK_CrmQuotationAuditEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmQuotationAuditEvents_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [ProductGroup] nvarchar(100) NOT NULL,
        [ProductCode] nvarchar(100) NULL,
        [ProductNameSnapshot] nvarchar(200) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Unit] nvarchar(40) NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [FeesAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_CrmQuotationLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmQuotationLines_CompanyId_QuotationId_Id] UNIQUE ([CompanyId], [QuotationId], [Id]),
        CONSTRAINT [FK_CrmQuotationLines_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE TABLE [CrmQuotationTechnicalSpecifications] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [QuotationLineId] int NULL,
        [Name] nvarchar(120) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        [Unit] nvarchar(40) NULL,
        [DisplayOrder] int NOT NULL,
        [SourceNote] nvarchar(500) NULL,
        CONSTRAINT [PK_CrmQuotationTechnicalSpecifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CrmQuotationTechnicalSpecifications_CrmQuotationLines_CompanyId_QuotationId_QuotationLineId] FOREIGN KEY ([CompanyId], [QuotationId], [QuotationLineId]) REFERENCES [CrmQuotationLines] ([CompanyId], [QuotationId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_CrmQuotationTechnicalSpecifications_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmQuotationApprovals_CompanyId_QuotationId_ApprovalType] ON [CrmQuotationApprovals] ([CompanyId], [QuotationId], [ApprovalType]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotationAuditEvents_CompanyId_QuotationId_OccurredAtUtc] ON [CrmQuotationAuditEvents] ([CompanyId], [QuotationId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmQuotationLines_CompanyId_QuotationId_LineNumber] ON [CrmQuotationLines] ([CompanyId], [QuotationId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotations_CompanyId_CustomerId] ON [CrmQuotations] ([CompanyId], [CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CrmQuotations_CompanyId_DocumentNumber_RevisionNumber] ON [CrmQuotations] ([CompanyId], [DocumentNumber], [RevisionNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotations_CompanyId_PriceRequestId] ON [CrmQuotations] ([CompanyId], [PriceRequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotations_CompanyId_Status_IssueDateUtc] ON [CrmQuotations] ([CompanyId], [Status], [IssueDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotations_CompanyId_SupersedesQuotationId] ON [CrmQuotations] ([CompanyId], [SupersedesQuotationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotationTechnicalSpecifications_CompanyId_QuotationId_DisplayOrder] ON [CrmQuotationTechnicalSpecifications] ([CompanyId], [QuotationId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    CREATE INDEX [IX_CrmQuotationTechnicalSpecifications_CompanyId_QuotationId_QuotationLineId] ON [CrmQuotationTechnicalSpecifications] ([CompanyId], [QuotationId], [QuotationLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207061830_AddCrmQuotations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207061830_AddCrmQuotations', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE TABLE [InventoryItems] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Sku] nvarchar(64) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [ReorderPoint] decimal(18,3) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_InventoryItems] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_InventoryItems_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_InventoryItems_ReorderPoint_NonNegative] CHECK ([ReorderPoint] >= (0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE TABLE [WarehouseLocations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Description] nvarchar(500) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_WarehouseLocations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_WarehouseLocations_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE TABLE [InventoryMovements] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [InventoryItemId] int NOT NULL,
        [WarehouseLocationId] int NOT NULL,
        [Type] int NOT NULL,
        [Quantity] decimal(18,3) NOT NULL,
        [ReferenceNumber] nvarchar(80) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_InventoryMovements] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_InventoryMovements_Quantity_Positive] CHECK ([Quantity] > (0)),
        CONSTRAINT [CK_InventoryMovements_Type_Valid] CHECK ([Type] IN (1, 2, 3, 4)),
        CONSTRAINT [FK_InventoryMovements_InventoryItems_CompanyId_InventoryItemId] FOREIGN KEY ([CompanyId], [InventoryItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_InventoryMovements_WarehouseLocations_CompanyId_WarehouseLocationId] FOREIGN KEY ([CompanyId], [WarehouseLocationId]) REFERENCES [WarehouseLocations] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InventoryItems_CompanyId_Sku] ON [InventoryItems] ([CompanyId], [Sku]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE INDEX [IX_InventoryMovements_CompanyId_InventoryItemId_WarehouseLocationId_OccurredAtUtc] ON [InventoryMovements] ([CompanyId], [InventoryItemId], [WarehouseLocationId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE INDEX [IX_InventoryMovements_CompanyId_WarehouseLocationId] ON [InventoryMovements] ([CompanyId], [WarehouseLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    CREATE UNIQUE INDEX [IX_WarehouseLocations_CompanyId_Code] ON [WarehouseLocations] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207110739_AddWarehouseInventoryLedger'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207110739_AddWarehouseInventoryLedger', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207135202_AlignQuotationAndServiceDeskSnapshot'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207135202_AlignQuotationAndServiceDeskSnapshot', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261207140728_AlignQuotationTenantForeignKeys'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261207140728_AlignQuotationTenantForeignKeys', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208050311_AddCompanyRoleMenuPermissions'
)
BEGIN
    CREATE TABLE [CompanyMenuPermissions] (
        [CompanyId] int NOT NULL,
        [Role] nvarchar(40) NOT NULL,
        [MenuKey] nvarchar(60) NOT NULL,
        [IsAllowed] bit NOT NULL,
        [UpdatedByUserId] nvarchar(450) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CompanyMenuPermissions] PRIMARY KEY ([CompanyId], [Role], [MenuKey])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208050311_AddCompanyRoleMenuPermissions'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208050311_AddCompanyRoleMenuPermissions', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE TABLE [ProjectBaselines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [Version] int NOT NULL,
        [Name] nvarchar(140) NOT NULL,
        [BaselineStart] datetime2 NOT NULL,
        [BaselineEnd] datetime2 NULL,
        [ApprovedBudget] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [IsCurrent] bit NOT NULL,
        CONSTRAINT [PK_ProjectBaselines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectBaselines_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE TABLE [ProjectPhases] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [Name] nvarchar(140) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [SequenceOrder] int NOT NULL,
        [PlannedStart] datetime2 NOT NULL,
        [PlannedEnd] datetime2 NOT NULL,
        [ActualStart] datetime2 NULL,
        [ActualEnd] datetime2 NULL,
        [ProgressPercent] int NOT NULL,
        [Status] nvarchar(max) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_ProjectPhases] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProjectPhases_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProjectPhases_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE TABLE [ProjectProgressReports] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [ReportDate] datetime2 NOT NULL,
        [PlannedPercent] int NOT NULL,
        [ActualPercent] int NOT NULL,
        [ActualCost] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        [ReportedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProjectProgressReports] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectProgressReports_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE TABLE [ProjectRisks] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Probability] int NOT NULL,
        [Impact] int NOT NULL,
        [ResponsePlan] nvarchar(2000) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [IdentifiedAt] datetime2 NOT NULL,
        [ReviewAt] datetime2 NULL,
        CONSTRAINT [PK_ProjectRisks] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectRisks_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE TABLE [ProjectMilestones] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProjectId] int NOT NULL,
        [PhaseId] int NULL,
        [Title] nvarchar(160) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [PlannedAt] datetime2 NOT NULL,
        [CompletedAt] datetime2 NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_ProjectMilestones] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProjectMilestones_ProjectPhases_CompanyId_PhaseId] FOREIGN KEY ([CompanyId], [PhaseId]) REFERENCES [ProjectPhases] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProjectMilestones_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProjectBaselines_CompanyId_ProjectId] ON [ProjectBaselines] ([CompanyId], [ProjectId]) WHERE [IsCurrent] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProjectBaselines_CompanyId_ProjectId_Version] ON [ProjectBaselines] ([CompanyId], [ProjectId], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE INDEX [IX_ProjectMilestones_CompanyId_PhaseId] ON [ProjectMilestones] ([CompanyId], [PhaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE INDEX [IX_ProjectMilestones_CompanyId_ProjectId_PlannedAt] ON [ProjectMilestones] ([CompanyId], [ProjectId], [PlannedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE INDEX [IX_ProjectPhases_CompanyId_ProjectId_SequenceOrder] ON [ProjectPhases] ([CompanyId], [ProjectId], [SequenceOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE INDEX [IX_ProjectProgressReports_CompanyId_ProjectId_ReportDate] ON [ProjectProgressReports] ([CompanyId], [ProjectId], [ReportDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    CREATE INDEX [IX_ProjectRisks_CompanyId_ProjectId_Status_Impact_Probability] ON [ProjectRisks] ([CompanyId], [ProjectId], [Status], [Impact], [Probability]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208070928_AddProjectControl'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208070928_AddProjectControl', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208133145_AddPersonnelModule'
)
BEGIN
    CREATE TABLE [Personnel] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [EmployeeNumber] nvarchar(32) NOT NULL,
        [FirstName] nvarchar(80) NOT NULL,
        [LastName] nvarchar(80) NOT NULL,
        [Department] nvarchar(100) NOT NULL,
        [PositionTitle] nvarchar(100) NOT NULL,
        [EmploymentStatus] int NOT NULL,
        [HireDate] date NULL,
        [WorkEmail] nvarchar(160) NULL,
        [WorkPhone] nvarchar(32) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Personnel] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Personnel_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208133145_AddPersonnelModule'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Personnel_CompanyId_EmployeeNumber] ON [Personnel] ([CompanyId], [EmployeeNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208133145_AddPersonnelModule'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208133145_AddPersonnelModule', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE TABLE [CorrespondenceRegistries] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [IsActive] bit NOT NULL,
        [CurrentYear] int NOT NULL,
        [LastIncomingNumber] int NOT NULL,
        [LastOutgoingNumber] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CorrespondenceRegistries] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CorrespondenceRegistries_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CorrespondenceRegistries_CompanyId_Code] ON [CorrespondenceRegistries] ([CompanyId], [Code]) WHERE [CompanyId] IS NOT NULL AND [Code] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE TABLE [CorrespondenceLetters] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RegistryId] int NOT NULL,
        [Direction] nvarchar(16) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [RegisterYear] int NULL,
        [RegisterNumber] int NULL,
        [RegisterCode] nvarchar(60) NULL,
        [Subject] nvarchar(300) NOT NULL,
        [SenderName] nvarchar(200) NULL,
        [SenderOrganization] nvarchar(200) NULL,
        [SenderReferenceNumber] nvarchar(80) NULL,
        [SenderLetterDate] datetime2 NULL,
        [RecipientName] nvarchar(200) NULL,
        [RecipientOrganization] nvarchar(200) NULL,
        [SignerUserId] nvarchar(450) NULL,
        [Classification] nvarchar(40) NULL,
        [Keywords] nvarchar(500) NULL,
        [Summary] nvarchar(4000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [RegisteredByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [RegisteredAtUtc] datetime2 NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [AnnulmentReason] nvarchar(1000) NULL,
        CONSTRAINT [PK_CorrespondenceLetters] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CorrespondenceLetters_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CorrespondenceLetters_CorrespondenceRegistries_CompanyId_RegistryId] FOREIGN KEY ([CompanyId], [RegistryId]) REFERENCES [CorrespondenceRegistries] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CorrespondenceLetters_CompanyId_RegistryId_Direction_RegisterYear_RegisterNumber] ON [CorrespondenceLetters] ([CompanyId], [RegistryId], [Direction], [RegisterYear], [RegisterNumber]) WHERE [RegisterNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE INDEX [IX_CorrespondenceLetters_CompanyId_Direction_Status_CreatedAtUtc] ON [CorrespondenceLetters] ([CompanyId], [Direction], [Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE TABLE [CorrespondenceRoutes] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [LetterId] bigint NOT NULL,
        [FromUserId] nvarchar(450) NOT NULL,
        [ToUserId] nvarchar(450) NOT NULL,
        [Note] nvarchar(2000) NULL,
        [DueAtUtc] datetime2 NULL,
        [RoutedAtUtc] datetime2 NOT NULL,
        [SeenAtUtc] datetime2 NULL,
        [ActionedAtUtc] datetime2 NULL,
        [ActionNote] nvarchar(2000) NULL,
        CONSTRAINT [PK_CorrespondenceRoutes] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CorrespondenceRoutes_CorrespondenceLetters_CompanyId_LetterId] FOREIGN KEY ([CompanyId], [LetterId]) REFERENCES [CorrespondenceLetters] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE INDEX [IX_CorrespondenceRoutes_CompanyId_ToUserId_ActionedAtUtc_RoutedAtUtc] ON [CorrespondenceRoutes] ([CompanyId], [ToUserId], [ActionedAtUtc], [RoutedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE TABLE [CorrespondenceAttachments] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [LetterId] bigint NOT NULL,
        [StoredName] nvarchar(260) NOT NULL,
        [OriginalName] nvarchar(260) NOT NULL,
        [ContentType] nvarchar(160) NOT NULL,
        [SizeBytes] bigint NOT NULL,
        [UploadedByUserId] nvarchar(450) NOT NULL,
        [UploadedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CorrespondenceAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CorrespondenceAttachments_CorrespondenceLetters_CompanyId_LetterId] FOREIGN KEY ([CompanyId], [LetterId]) REFERENCES [CorrespondenceLetters] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    CREATE INDEX [IX_CorrespondenceAttachments_CompanyId_LetterId] ON [CorrespondenceAttachments] ([CompanyId], [LetterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208150000_AddFormalCorrespondence'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208150000_AddFormalCorrespondence', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208180000_AddUserEquipmentRegister'
)
BEGIN
    CREATE TABLE [UserEquipment] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [AssetTag] nvarchar(40) NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Manufacturer] nvarchar(100) NOT NULL,
        [Model] nvarchar(100) NOT NULL,
        [SerialNumber] nvarchar(120) NOT NULL,
        [Location] nvarchar(160) NOT NULL,
        [Condition] nvarchar(40) NOT NULL,
        [Status] nvarchar(40) NOT NULL,
        [AssignedUserId] nvarchar(450) NULL,
        [AssignedAtUtc] datetime2 NULL,
        [ReturnedAtUtc] datetime2 NULL,
        [PurchasedAt] datetime2 NULL,
        [PurchasePrice] decimal(18,2) NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_UserEquipment] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208180000_AddUserEquipmentRegister'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_UserEquipment_CompanyId_AssetTag] ON [UserEquipment] ([CompanyId], [AssetTag]) WHERE [CompanyId] IS NOT NULL AND [AssetTag] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208180000_AddUserEquipmentRegister'
)
BEGIN
    CREATE INDEX [IX_UserEquipment_CompanyId_AssignedUserId_Status] ON [UserEquipment] ([CompanyId], [AssignedUserId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208180000_AddUserEquipmentRegister'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208180000_AddUserEquipmentRegister', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208190000_AddCompanyUserGroups'
)
BEGIN
    CREATE TABLE [CompanyUserGroups] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [GroupType] nvarchar(40) NOT NULL,
        [Description] nvarchar(1000) NOT NULL,
        [ManagerUserId] nvarchar(450) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_CompanyUserGroups] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CompanyUserGroups_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208190000_AddCompanyUserGroups'
)
BEGIN
    CREATE TABLE [CompanyUserGroupMembers] (
        [CompanyId] int NOT NULL,
        [GroupId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [AssignedAtUtc] datetime2 NOT NULL,
        [AssignedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_CompanyUserGroupMembers] PRIMARY KEY ([CompanyId], [GroupId], [UserId]),
        CONSTRAINT [FK_CompanyUserGroupMembers_CompanyUserGroups_CompanyId_GroupId] FOREIGN KEY ([CompanyId], [GroupId]) REFERENCES [CompanyUserGroups] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208190000_AddCompanyUserGroups'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CompanyUserGroups_CompanyId_Code] ON [CompanyUserGroups] ([CompanyId], [Code]) WHERE [CompanyId] IS NOT NULL AND [Code] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208190000_AddCompanyUserGroups'
)
BEGIN
    CREATE INDEX [IX_CompanyUserGroups_CompanyId_ManagerUserId] ON [CompanyUserGroups] ([CompanyId], [ManagerUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261208190000_AddCompanyUserGroups'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261208190000_AddCompanyUserGroups', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209062050_AddNativePersonnelOrdersAndLeave'
)
BEGIN
    CREATE TABLE [PersonnelEmploymentOrders] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PersonnelId] int NOT NULL,
        [OrderNumber] nvarchar(40) NOT NULL,
        [IssueDate] date NOT NULL,
        [EffectiveDate] date NOT NULL,
        [Department] nvarchar(100) NOT NULL,
        [PositionTitle] nvarchar(100) NOT NULL,
        [JobTitle] nvarchar(100) NULL,
        [EmploymentType] nvarchar(80) NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_PersonnelEmploymentOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PersonnelEmploymentOrders_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PersonnelEmploymentOrders_Personnel_CompanyId_PersonnelId] FOREIGN KEY ([CompanyId], [PersonnelId]) REFERENCES [Personnel] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209062050_AddNativePersonnelOrdersAndLeave'
)
BEGIN
    CREATE TABLE [PersonnelLeaveRequests] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PersonnelId] int NOT NULL,
        [LeaveType] nvarchar(40) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [RequestedDays] decimal(6,2) NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [Status] int NOT NULL,
        [RequestedByUserId] nvarchar(450) NOT NULL,
        [ReviewedByUserId] nvarchar(450) NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [ReviewNote] nvarchar(1000) NULL,
        CONSTRAINT [PK_PersonnelLeaveRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PersonnelLeaveRequests_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PersonnelLeaveRequests_Personnel_CompanyId_PersonnelId] FOREIGN KEY ([CompanyId], [PersonnelId]) REFERENCES [Personnel] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209062050_AddNativePersonnelOrdersAndLeave'
)
BEGIN
    CREATE INDEX [IX_PersonnelEmploymentOrders_CompanyId_PersonnelId_EffectiveDate] ON [PersonnelEmploymentOrders] ([CompanyId], [PersonnelId], [EffectiveDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209062050_AddNativePersonnelOrdersAndLeave'
)
BEGIN
    CREATE INDEX [IX_PersonnelLeaveRequests_CompanyId_PersonnelId_Status_StartDate] ON [PersonnelLeaveRequests] ([CompanyId], [PersonnelId], [Status], [StartDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209062050_AddNativePersonnelOrdersAndLeave'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209062050_AddNativePersonnelOrdersAndLeave', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [BirthDate] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [EmploymentStatusConfirmed] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [EmploymentType] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [ExternalEmployeeCode] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [ExternalRecordId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [ExternalSource] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [FatherName] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [HomeAddress] nvarchar(1024) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [MobilePhone] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [NationalCode] nvarchar(16) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    ALTER TABLE [Personnel] ADD [PersonalEmail] nvarchar(160) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Personnel_CompanyId_ExternalSource_ExternalEmployeeCode] ON [Personnel] ([CompanyId], [ExternalSource], [ExternalEmployeeCode]) WHERE [ExternalSource] IS NOT NULL AND [ExternalEmployeeCode] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Personnel_CompanyId_ExternalSource_ExternalRecordId] ON [Personnel] ([CompanyId], [ExternalSource], [ExternalRecordId]) WHERE [ExternalSource] IS NOT NULL AND [ExternalRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209065231_AddPersonnelLegacyImportFields'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209065231_AddPersonnelLegacyImportFields', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209070312_AddPersonnelHomePhone'
)
BEGIN
    ALTER TABLE [Personnel] ADD [HomePhone] nvarchar(32) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209070312_AddPersonnelHomePhone'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209070312_AddPersonnelHomePhone', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[InventoryMovements]') AND [c].[name] = N'Quantity');
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [InventoryMovements] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [InventoryMovements] ALTER COLUMN [Quantity] decimal(18,6) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    ALTER TABLE [InventoryMovements] ADD [InventoryLotId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    CREATE TABLE [InventoryLots] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [InventoryItemId] int NOT NULL,
        [LotCode] nvarchar(48) NOT NULL,
        [SupplierName] nvarchar(160) NULL,
        [SupplierLotCode] nvarchar(80) NULL,
        [ReceivingDocumentNumber] nvarchar(80) NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [ExpiryDate] datetime2 NULL,
        [QualityStatus] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_InventoryLots] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_InventoryLots_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [AK_InventoryLots_CompanyId_InventoryItemId_Id] UNIQUE ([CompanyId], [InventoryItemId], [Id]),
        CONSTRAINT [FK_InventoryLots_InventoryItems_CompanyId_InventoryItemId] FOREIGN KEY ([CompanyId], [InventoryItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    CREATE INDEX [IX_InventoryMovements_CompanyId_InventoryItemId_InventoryLotId] ON [InventoryMovements] ([CompanyId], [InventoryItemId], [InventoryLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InventoryLots_CompanyId_InventoryItemId_LotCode] ON [InventoryLots] ([CompanyId], [InventoryItemId], [LotCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    ALTER TABLE [InventoryMovements] ADD CONSTRAINT [FK_InventoryMovements_InventoryLots_CompanyId_InventoryItemId_InventoryLotId] FOREIGN KEY ([CompanyId], [InventoryItemId], [InventoryLotId]) REFERENCES [InventoryLots] ([CompanyId], [InventoryItemId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209080411_AddInventoryLotTraceability'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209080411_AddInventoryLotTraceability', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ManufacturingBoms] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductItemId] int NOT NULL,
        [Version] nvarchar(40) NOT NULL,
        [OutputQuantity] decimal(18,6) NOT NULL,
        [Status] int NOT NULL,
        [EffectiveFromUtc] datetime2 NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ManufacturingBoms] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ManufacturingBoms_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ManufacturingBoms_InventoryItems_CompanyId_ProductItemId] FOREIGN KEY ([CompanyId], [ProductItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ManufacturingCorrectiveActions] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NULL,
        [SourceLotId] bigint NULL,
        [Title] nvarchar(200) NOT NULL,
        [RootCause] nvarchar(2000) NOT NULL,
        [CorrectiveAction] nvarchar(2000) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [DueAtUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [EffectivenessEvidence] nvarchar(2000) NULL,
        [EffectivenessScore] decimal(5,2) NULL,
        [EffectivenessVerifiedAtUtc] datetime2 NULL,
        [VerifiedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ManufacturingCorrectiveActions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ManufacturingBomLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [BomId] int NOT NULL,
        [ComponentItemId] int NOT NULL,
        [QuantityPerOutput] decimal(18,6) NOT NULL,
        [ScrapAllowancePercent] decimal(9,4) NOT NULL,
        [Sequence] int NOT NULL,
        [Notes] nvarchar(300) NULL,
        CONSTRAINT [PK_ManufacturingBomLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ManufacturingBomLines_InventoryItems_CompanyId_ComponentItemId] FOREIGN KEY ([CompanyId], [ComponentItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ManufacturingBomLines_ManufacturingBoms_CompanyId_BomId] FOREIGN KEY ([CompanyId], [BomId]) REFERENCES [ManufacturingBoms] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ProductionOrders] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [OrderNumber] nvarchar(48) NOT NULL,
        [BomId] int NOT NULL,
        [ProductItemId] int NOT NULL,
        [PlannedQuantity] decimal(18,6) NOT NULL,
        [GoodQuantity] decimal(18,6) NOT NULL,
        [ScrapQuantity] decimal(18,6) NOT NULL,
        [ReworkQuantity] decimal(18,6) NOT NULL,
        [Status] int NOT NULL,
        [PlannedStartUtc] datetime2 NOT NULL,
        [StartedAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionOrders_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProductionOrders_InventoryItems_CompanyId_ProductItemId] FOREIGN KEY ([CompanyId], [ProductItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOrders_ManufacturingBoms_CompanyId_BomId] FOREIGN KEY ([CompanyId], [BomId]) REFERENCES [ManufacturingBoms] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ProductionCostEntries] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [Category] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionCostEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionCostEntries_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ProductionMaterialIssues] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [ComponentItemId] int NOT NULL,
        [InventoryLotId] bigint NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UnitCostSnapshot] decimal(18,6) NOT NULL,
        [ExtendedCost] decimal(18,2) NOT NULL,
        [IssuedByUserId] nvarchar(450) NOT NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [ReferenceNumber] nvarchar(80) NULL,
        CONSTRAINT [PK_ProductionMaterialIssues] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionMaterialIssues_InventoryLots_CompanyId_ComponentItemId_InventoryLotId] FOREIGN KEY ([CompanyId], [ComponentItemId], [InventoryLotId]) REFERENCES [InventoryLots] ([CompanyId], [InventoryItemId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionMaterialIssues_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ProductionOperationEntries] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [OperationCode] nvarchar(40) NOT NULL,
        [OperationName] nvarchar(120) NOT NULL,
        [Sequence] int NOT NULL,
        [PlannedMinutes] decimal(12,2) NOT NULL,
        [ActualMinutes] decimal(12,2) NOT NULL,
        [LaborMinutes] decimal(12,2) NOT NULL,
        [MachineMinutes] decimal(12,2) NOT NULL,
        [EnergyKwh] decimal(18,4) NOT NULL,
        [InputQuantity] decimal(18,6) NOT NULL,
        [GoodQuantity] decimal(18,6) NOT NULL,
        [ScrapQuantity] decimal(18,6) NOT NULL,
        [ReworkQuantity] decimal(18,6) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_ProductionOperationEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionOperationEntries_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE TABLE [ProductionOutputs] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [FinishedLotId] bigint NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [ProducedAtUtc] datetime2 NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_ProductionOutputs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionOutputs_InventoryLots_CompanyId_FinishedLotId] FOREIGN KEY ([CompanyId], [FinishedLotId]) REFERENCES [InventoryLots] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionOutputs_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ManufacturingBomLines_CompanyId_BomId_Sequence] ON [ManufacturingBomLines] ([CompanyId], [BomId], [Sequence]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ManufacturingBomLines_CompanyId_ComponentItemId] ON [ManufacturingBomLines] ([CompanyId], [ComponentItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ManufacturingBoms_CompanyId_ProductItemId_Version] ON [ManufacturingBoms] ([CompanyId], [ProductItemId], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ManufacturingCorrectiveActions_CompanyId_Status_DueAtUtc] ON [ManufacturingCorrectiveActions] ([CompanyId], [Status], [DueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionCostEntries_CompanyId_ProductionOrderId_Category_OccurredAtUtc] ON [ProductionCostEntries] ([CompanyId], [ProductionOrderId], [Category], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialIssues_CompanyId_ComponentItemId_InventoryLotId] ON [ProductionMaterialIssues] ([CompanyId], [ComponentItemId], [InventoryLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialIssues_CompanyId_ProductionOrderId_ComponentItemId_IssuedAtUtc] ON [ProductionMaterialIssues] ([CompanyId], [ProductionOrderId], [ComponentItemId], [IssuedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionOperationEntries_CompanyId_ProductionOrderId_Sequence_StartedAtUtc] ON [ProductionOperationEntries] ([CompanyId], [ProductionOrderId], [Sequence], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_CompanyId_BomId] ON [ProductionOrders] ([CompanyId], [BomId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionOrders_CompanyId_OrderNumber] ON [ProductionOrders] ([CompanyId], [OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_CompanyId_ProductItemId] ON [ProductionOrders] ([CompanyId], [ProductItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionOutputs_CompanyId_FinishedLotId] ON [ProductionOutputs] ([CompanyId], [FinishedLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    CREATE INDEX [IX_ProductionOutputs_CompanyId_ProductionOrderId_ProducedAtUtc] ON [ProductionOutputs] ([CompanyId], [ProductionOrderId], [ProducedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209084944_AddManufacturingExecutionCore'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209084944_AddManufacturingExecutionCore', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209085329_AddManufacturingLotCostSnapshots'
)
BEGIN
    ALTER TABLE [ProductionMaterialIssues] ADD [CurrencyCode] nvarchar(3) NOT NULL DEFAULT N'IRR';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209085329_AddManufacturingLotCostSnapshots'
)
BEGIN
    ALTER TABLE [InventoryLots] ADD [CurrencyCode] nvarchar(3) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209085329_AddManufacturingLotCostSnapshots'
)
BEGIN
    ALTER TABLE [InventoryLots] ADD [UnitCost] decimal(18,6) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209085329_AddManufacturingLotCostSnapshots'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209085329_AddManufacturingLotCostSnapshots', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209090634_AddCompanyInventoryCostingPolicy'
)
BEGIN
    CREATE TABLE [CompanyCostingPolicies] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ValuationMethod] int NOT NULL,
        [ReportingFramework] int NOT NULL,
        [PhysicalPickingMethod] int NOT NULL,
        [ManagementOnly] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [EffectiveFromUtc] datetime2 NOT NULL,
        [ApprovedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CompanyCostingPolicies] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CompanyCostingPolicies_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209090634_AddCompanyInventoryCostingPolicy'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_CompanyCostingPolicies_CompanyId_IsActive] ON [CompanyCostingPolicies] ([CompanyId], [IsActive]) WHERE [IsActive] = 1');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209090634_AddCompanyInventoryCostingPolicy'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209090634_AddCompanyInventoryCostingPolicy', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209091145_AddProductionIssueValuationAudit'
)
BEGIN
    ALTER TABLE [ProductionMaterialIssues] ADD [ValuationLayerDetailsJson] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209091145_AddProductionIssueValuationAudit'
)
BEGIN
    ALTER TABLE [ProductionMaterialIssues] ADD [ValuationMethod] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209091145_AddProductionIssueValuationAudit'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209091145_AddProductionIssueValuationAudit', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209150000_AddCompanySupportPeriod'
)
BEGIN
    ALTER TABLE [Companies] ADD [SupportStartedAtUtc] datetime2 NOT NULL DEFAULT (SYSUTCDATETIME());
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209150000_AddCompanySupportPeriod'
)
BEGIN
    ALTER TABLE [Companies] ADD [SupportEndsAtUtc] datetime2 NOT NULL DEFAULT (DATEADD(year, 1, SYSUTCDATETIME()));
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261209150000_AddCompanySupportPeriod'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261209150000_AddCompanySupportPeriod', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionOperationEntries] ADD [DowntimeMinutes] decimal(12,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD [CostRateId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD [QuantitySnapshot] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD [SourceOperationEntryId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD [UnitRateSnapshot] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionOperationEntries] ADD CONSTRAINT [AK_ProductionOperationEntries_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    CREATE TABLE [ManufacturingCostRates] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RateType] int NOT NULL,
        [UnitRate] decimal(18,6) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [EffectiveFromUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ManufacturingCostRates] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ManufacturingCostRates_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ManufacturingCostRates_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    CREATE INDEX [IX_ProductionCostEntries_CompanyId_CostRateId] ON [ProductionCostEntries] ([CompanyId], [CostRateId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionCostEntries_CompanyId_SourceOperationEntryId_CostRateId] ON [ProductionCostEntries] ([CompanyId], [SourceOperationEntryId], [CostRateId]) WHERE [SourceOperationEntryId] IS NOT NULL AND [CostRateId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ManufacturingCostRates_CompanyId_RateType_EffectiveFromUtc] ON [ManufacturingCostRates] ([CompanyId], [RateType], [EffectiveFromUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD CONSTRAINT [FK_ProductionCostEntries_ManufacturingCostRates_CompanyId_CostRateId] FOREIGN KEY ([CompanyId], [CostRateId]) REFERENCES [ManufacturingCostRates] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD CONSTRAINT [FK_ProductionCostEntries_ProductionOperationEntries_CompanyId_SourceOperationEntryId] FOREIGN KEY ([CompanyId], [SourceOperationEntryId]) REFERENCES [ProductionOperationEntries] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210064948_AddManufacturingOperationCostRates'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210064948_AddManufacturingOperationCostRates', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE TABLE [PayrollPeriods] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PersianYear] int NOT NULL,
        [PersianMonth] int NOT NULL,
        [PayDate] datetime2 NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ClosedByUserId] nvarchar(450) NULL,
        [ClosedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_PayrollPeriods] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PayrollPeriods_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE TABLE [PayrollSlips] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PeriodId] int NOT NULL,
        [PersonnelId] int NOT NULL,
        [EmployeeNumberSnapshot] nvarchar(40) NOT NULL,
        [EmployeeNameSnapshot] nvarchar(180) NOT NULL,
        [BaseAmount] decimal(18,2) NOT NULL,
        [BenefitsTotal] decimal(18,2) NOT NULL,
        [DeductionsTotal] decimal(18,2) NOT NULL,
        [EmployerCostTotal] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [EmployeeInsuranceAmount] decimal(18,2) NOT NULL,
        [EmployerInsuranceAmount] decimal(18,2) NOT NULL,
        [NetPay] decimal(18,2) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Notes] nvarchar(1000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [IssuedByUserId] nvarchar(450) NULL,
        [IssuedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_PayrollSlips] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PayrollSlips_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PayrollSlips_PayrollPeriods_CompanyId_PeriodId] FOREIGN KEY ([CompanyId], [PeriodId]) REFERENCES [PayrollPeriods] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PayrollSlips_Personnel_CompanyId_PersonnelId] FOREIGN KEY ([CompanyId], [PersonnelId]) REFERENCES [Personnel] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE TABLE [PayrollSlipLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SlipId] int NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_PayrollSlipLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PayrollSlipLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PayrollSlipLines_PayrollSlips_CompanyId_SlipId] FOREIGN KEY ([CompanyId], [SlipId]) REFERENCES [PayrollSlips] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PayrollPeriods_CompanyId_PersianYear_PersianMonth] ON [PayrollPeriods] ([CompanyId], [PersianYear], [PersianMonth]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE INDEX [IX_PayrollSlipLines_CompanyId_SlipId] ON [PayrollSlipLines] ([CompanyId], [SlipId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PayrollSlips_CompanyId_PeriodId_PersonnelId] ON [PayrollSlips] ([CompanyId], [PeriodId], [PersonnelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    CREATE INDEX [IX_PayrollSlips_CompanyId_PersonnelId] ON [PayrollSlips] ([CompanyId], [PersonnelId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210092855_AddPortalPayrollIssuance'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210092855_AddPortalPayrollIssuance', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE TABLE [MaintenanceAssets] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [AssetCode] nvarchar(40) NOT NULL,
        [Name] nvarchar(160) NOT NULL,
        [ParentAssetId] int NULL,
        [Manufacturer] nvarchar(100) NULL,
        [Model] nvarchar(100) NULL,
        [SerialNumber] nvarchar(120) NULL,
        [Location] nvarchar(160) NULL,
        [Criticality] int NOT NULL,
        [Strategy] int NOT NULL,
        [IsActive] bit NOT NULL,
        [TechnicalNotes] nvarchar(2000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenanceAssets] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MaintenanceAssets_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE TABLE [MaintenancePlans] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [AssetId] int NOT NULL,
        [Title] nvarchar(160) NOT NULL,
        [IntervalDays] int NOT NULL,
        [LastPerformedAtUtc] datetime2 NOT NULL,
        [NextDueAtUtc] datetime2 NOT NULL,
        [Checklist] nvarchar(3000) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenancePlans] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MaintenancePlans_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_MaintenancePlans_MaintenanceAssets_CompanyId_AssetId] FOREIGN KEY ([CompanyId], [AssetId]) REFERENCES [MaintenanceAssets] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE TABLE [MaintenanceWorkOrders] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderNumber] nvarchar(48) NOT NULL,
        [AssetId] int NOT NULL,
        [PlanId] int NULL,
        [WorkType] int NOT NULL,
        [Status] int NOT NULL,
        [ScheduledAtUtc] datetime2 NOT NULL,
        [OpenedAtUtc] datetime2 NOT NULL,
        [StartedAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [DowntimeMinutes] decimal(12,2) NOT NULL,
        [LaborMinutes] decimal(12,2) NOT NULL,
        [FailureCause] nvarchar(2000) NULL,
        [WorkPerformed] nvarchar(2000) NULL,
        [SafetyNotes] nvarchar(2000) NULL,
        [ResponsibleUserId] nvarchar(450) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ClosedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_MaintenanceWorkOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceWorkOrders_MaintenanceAssets_CompanyId_AssetId] FOREIGN KEY ([CompanyId], [AssetId]) REFERENCES [MaintenanceAssets] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceWorkOrders_MaintenancePlans_CompanyId_PlanId] FOREIGN KEY ([CompanyId], [PlanId]) REFERENCES [MaintenancePlans] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceAssets_CompanyId_AssetCode] ON [MaintenanceAssets] ([CompanyId], [AssetCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE INDEX [IX_MaintenanceAssets_CompanyId_Criticality_IsActive] ON [MaintenanceAssets] ([CompanyId], [Criticality], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_CompanyId_AssetId] ON [MaintenancePlans] ([CompanyId], [AssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE INDEX [IX_MaintenancePlans_CompanyId_IsActive_NextDueAtUtc] ON [MaintenancePlans] ([CompanyId], [IsActive], [NextDueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrders_CompanyId_AssetId_Status_ScheduledAtUtc] ON [MaintenanceWorkOrders] ([CompanyId], [AssetId], [Status], [ScheduledAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrders_CompanyId_PlanId] ON [MaintenanceWorkOrders] ([CompanyId], [PlanId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceWorkOrders_CompanyId_WorkOrderNumber] ON [MaintenanceWorkOrders] ([CompanyId], [WorkOrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210125424_AddMaintenanceManagementCore'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210125424_AddMaintenanceManagementCore', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenancePlans] ADD [RequiredSkill] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenancePlans] ADD [RequiredTools] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenancePlans] ADD [SafetyRequirements] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [CapacityUnit] nvarchar(30) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [InstalledAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [ManualReference] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [RatedCapacity] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [WarrantyEndsAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [WarrantyReference] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    CREATE INDEX [IX_MaintenanceAssets_CompanyId_ParentAssetId] ON [MaintenanceAssets] ([CompanyId], [ParentAssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD CONSTRAINT [FK_MaintenanceAssets_MaintenanceAssets_CompanyId_ParentAssetId] FOREIGN KEY ([CompanyId], [ParentAssetId]) REFERENCES [MaintenanceAssets] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210130217_ExtendMaintenanceAssetAndPlanData'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210130217_ExtendMaintenanceAssetAndPlanData', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [CorrectiveAction] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [FailureMechanism] nvarchar(160) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [FailureMode] nvarchar(160) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [ImmediateAction] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [IsRepeatFailure] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [OperatingCounterUnit] nvarchar(20) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [OperatingHoursAtFailure] decimal(18,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [PreventiveAction] nvarchar(2000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [ProductionImpactMinutes] decimal(12,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [RootCauseAnalysis] nvarchar(3000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [RootCauseCategory] nvarchar(120) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD CONSTRAINT [AK_MaintenanceWorkOrders_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    ALTER TABLE [InventoryMovements] ADD CONSTRAINT [AK_InventoryMovements_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE TABLE [MaintenanceKpiDefinitions] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(160) NOT NULL,
        [Formula] nvarchar(2000) NOT NULL,
        [Unit] nvarchar(80) NOT NULL,
        [CalculationBoundary] nvarchar(1000) NOT NULL,
        [DataSource] nvarchar(300) NOT NULL,
        [Frequency] nvarchar(60) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [TargetValue] decimal(18,4) NULL,
        [WarningThreshold] decimal(18,4) NULL,
        [IsApproved] bit NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [IsActive] bit NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenanceKpiDefinitions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MaintenanceKpiDefinitions_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE TABLE [MaintenanceWorkOrderParts] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderId] bigint NOT NULL,
        [InventoryItemId] int NOT NULL,
        [InventoryLotId] bigint NOT NULL,
        [WarehouseLocationId] int NOT NULL,
        [InventoryMovementId] bigint NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UnitCostSnapshot] decimal(18,6) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [IssuedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_MaintenanceWorkOrderParts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceWorkOrderParts_InventoryItems_CompanyId_InventoryItemId] FOREIGN KEY ([CompanyId], [InventoryItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceWorkOrderParts_InventoryLots_CompanyId_InventoryItemId_InventoryLotId] FOREIGN KEY ([CompanyId], [InventoryItemId], [InventoryLotId]) REFERENCES [InventoryLots] ([CompanyId], [InventoryItemId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceWorkOrderParts_InventoryMovements_CompanyId_InventoryMovementId] FOREIGN KEY ([CompanyId], [InventoryMovementId]) REFERENCES [InventoryMovements] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceWorkOrderParts_MaintenanceWorkOrders_CompanyId_WorkOrderId] FOREIGN KEY ([CompanyId], [WorkOrderId]) REFERENCES [MaintenanceWorkOrders] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceWorkOrderParts_WarehouseLocations_CompanyId_WarehouseLocationId] FOREIGN KEY ([CompanyId], [WarehouseLocationId]) REFERENCES [WarehouseLocations] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceKpiDefinitions_CompanyId_Code] ON [MaintenanceKpiDefinitions] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE INDEX [IX_MaintenanceKpiDefinitions_CompanyId_IsActive_IsApproved] ON [MaintenanceKpiDefinitions] ([CompanyId], [IsActive], [IsApproved]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrderParts_CompanyId_InventoryItemId_InventoryLotId] ON [MaintenanceWorkOrderParts] ([CompanyId], [InventoryItemId], [InventoryLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceWorkOrderParts_CompanyId_InventoryMovementId] ON [MaintenanceWorkOrderParts] ([CompanyId], [InventoryMovementId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrderParts_CompanyId_WarehouseLocationId] ON [MaintenanceWorkOrderParts] ([CompanyId], [WarehouseLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrderParts_CompanyId_WorkOrderId_IssuedAtUtc] ON [MaintenanceWorkOrderParts] ([CompanyId], [WorkOrderId], [IssuedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261210133249_AddMaintenanceReliabilityKpis'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261210133249_AddMaintenanceReliabilityKpis', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [CompanySuggestionPolicies] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [MinimumCommitteeVotes] int NOT NULL,
        [ReviewSlaDays] int NOT NULL,
        [DecisionSlaDays] int NOT NULL,
        [RequirePilotForUrgent] bit NOT NULL,
        [RewardPolicyDescription] nvarchar(2000) NULL,
        [UpdatedByUserId] nvarchar(450) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_CompanySuggestionPolicies] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CompanySuggestionPolicies_DecisionSla] CHECK ([DecisionSlaDays] BETWEEN 1 AND 90),
        CONSTRAINT [CK_CompanySuggestionPolicies_MinimumVotes] CHECK ([MinimumCommitteeVotes] BETWEEN 1 AND 5),
        CONSTRAINT [CK_CompanySuggestionPolicies_ReviewSla] CHECK ([ReviewSlaDays] BETWEEN 1 AND 90)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [EmployeeSuggestions] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [TrackingCode] nvarchar(40) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [ProblemStatement] nvarchar(4000) NOT NULL,
        [ProposedSolution] nvarchar(4000) NOT NULL,
        [ExpectedBenefit] nvarchar(2000) NULL,
        [Department] nvarchar(160) NULL,
        [AffectedArea] nvarchar(160) NULL,
        [Category] int NOT NULL,
        [IsUrgent] bit NOT NULL,
        [SubmittedByUserId] nvarchar(450) NOT NULL,
        [AssignedReviewerUserId] nvarchar(450) NULL,
        [Status] int NOT NULL,
        [TechnicalScore] int NULL,
        [EconomicScore] int NULL,
        [SafetyQualityScore] int NULL,
        [ReviewNotes] nvarchar(3000) NULL,
        [DecisionReason] nvarchar(2000) NULL,
        [ImplementationOwnerUserId] nvarchar(450) NULL,
        [PilotStartUtc] datetime2 NULL,
        [PilotEndUtc] datetime2 NULL,
        [PilotBaseline] nvarchar(2000) NULL,
        [PilotTarget] nvarchar(2000) NULL,
        [VerifiedGrossBenefit] decimal(18,2) NULL,
        [ImplementationCost] decimal(18,2) NULL,
        [VerifiedNetBenefit] decimal(18,2) NULL,
        [BenefitEvidenceReference] nvarchar(1000) NULL,
        [BenefitVerifiedByUserId] nvarchar(450) NULL,
        [FinanceVerificationNote] nvarchar(2000) NULL,
        [BenefitVerifiedAtUtc] datetime2 NULL,
        [ProposedRewardAmount] decimal(18,2) NULL,
        [ApprovedRewardAmount] decimal(18,2) NULL,
        [RewardApprovedByUserId] nvarchar(450) NULL,
        [RewardPaidByUserId] nvarchar(450) NULL,
        [RolloutReference] nvarchar(500) NULL,
        [SopReference] nvarchar(300) NULL,
        [TrainingEvidenceReference] nvarchar(300) NULL,
        [EffectivenessReviewDueAtUtc] datetime2 NULL,
        [RewardPaymentReference] nvarchar(500) NULL,
        [RewardPaidAtUtc] datetime2 NULL,
        [RewardApprovedAtUtc] datetime2 NULL,
        [LastUpdatedByUserId] nvarchar(450) NOT NULL,
        [ReviewDueAtUtc] datetime2 NULL,
        [FirstReviewedAtUtc] datetime2 NULL,
        [DecisionDueAtUtc] datetime2 NULL,
        [DecisionAtUtc] datetime2 NULL,
        [SubmittedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EmployeeSuggestions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_EmployeeSuggestions_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_EmployeeSuggestions_BenefitsNonNegative] CHECK (([VerifiedGrossBenefit] IS NULL OR [VerifiedGrossBenefit] >= (0)) AND ([ImplementationCost] IS NULL OR [ImplementationCost] >= (0))),
        CONSTRAINT [CK_EmployeeSuggestions_EconomicScoreRange] CHECK ([EconomicScore] IS NULL OR ([EconomicScore] BETWEEN 0 AND 100)),
        CONSTRAINT [CK_EmployeeSuggestions_RewardsNonNegative] CHECK (([ProposedRewardAmount] IS NULL OR [ProposedRewardAmount] >= (0)) AND ([ApprovedRewardAmount] IS NULL OR [ApprovedRewardAmount] >= (0))),
        CONSTRAINT [CK_EmployeeSuggestions_SafetyQualityScoreRange] CHECK ([SafetyQualityScore] IS NULL OR ([SafetyQualityScore] BETWEEN 0 AND 100)),
        CONSTRAINT [CK_EmployeeSuggestions_TechnicalScoreRange] CHECK ([TechnicalScore] IS NULL OR ([TechnicalScore] BETWEEN 0 AND 100))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [SuggestionAttachments] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SuggestionId] int NOT NULL,
        [StorageKey] nvarchar(32) NOT NULL,
        [OriginalFileName] nvarchar(255) NOT NULL,
        [ContentType] nvarchar(128) NOT NULL,
        [Length] bigint NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [UploadedByUserId] nvarchar(450) NOT NULL,
        [UploadedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SuggestionAttachments] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SuggestionAttachments_Length] CHECK ([Length] BETWEEN 1 AND 5242880),
        CONSTRAINT [FK_SuggestionAttachments_EmployeeSuggestions_CompanyId_SuggestionId] FOREIGN KEY ([CompanyId], [SuggestionId]) REFERENCES [EmployeeSuggestions] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [SuggestionContributors] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SuggestionId] int NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [IsPrimarySubmitter] bit NOT NULL,
        [AddedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SuggestionContributors] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SuggestionContributors_EmployeeSuggestions_CompanyId_SuggestionId] FOREIGN KEY ([CompanyId], [SuggestionId]) REFERENCES [EmployeeSuggestions] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [SuggestionEffectivenessReviews] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SuggestionId] int NOT NULL,
        [ReviewPeriodMonths] int NOT NULL,
        [DueAtUtc] datetime2 NOT NULL,
        [ReviewedAtUtc] datetime2 NULL,
        [VerifiedNetBenefit] decimal(18,2) NULL,
        [OutcomeSummary] nvarchar(2000) NULL,
        [EvidenceReference] nvarchar(500) NULL,
        [ReviewerUserId] nvarchar(450) NULL,
        [IsEffective] bit NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_SuggestionEffectivenessReviews] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SuggestionEffectivenessReviews_Benefit] CHECK ([VerifiedNetBenefit] IS NULL OR [VerifiedNetBenefit] >= (0)),
        CONSTRAINT [CK_SuggestionEffectivenessReviews_Period] CHECK ([ReviewPeriodMonths] IN (3, 6, 12)),
        CONSTRAINT [FK_SuggestionEffectivenessReviews_EmployeeSuggestions_CompanyId_SuggestionId] FOREIGN KEY ([CompanyId], [SuggestionId]) REFERENCES [EmployeeSuggestions] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [SuggestionEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SuggestionId] int NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [EventType] nvarchar(40) NOT NULL,
        [Details] nvarchar(1000) NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SuggestionEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SuggestionEvents_EmployeeSuggestions_CompanyId_SuggestionId] FOREIGN KEY ([CompanyId], [SuggestionId]) REFERENCES [EmployeeSuggestions] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE TABLE [SuggestionReviewVotes] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SuggestionId] int NOT NULL,
        [ReviewerUserId] nvarchar(450) NOT NULL,
        [TechnicalScore] int NOT NULL,
        [EconomicScore] int NOT NULL,
        [SafetyQualityScore] int NOT NULL,
        [Recommendation] int NOT NULL,
        [Comment] nvarchar(1000) NULL,
        [VotedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SuggestionReviewVotes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_SuggestionReviewVotes_ScoresRange] CHECK ([TechnicalScore] BETWEEN 0 AND 100 AND [EconomicScore] BETWEEN 0 AND 100 AND [SafetyQualityScore] BETWEEN 0 AND 100),
        CONSTRAINT [FK_SuggestionReviewVotes_EmployeeSuggestions_CompanyId_SuggestionId] FOREIGN KEY ([CompanyId], [SuggestionId]) REFERENCES [EmployeeSuggestions] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CompanySuggestionPolicies_CompanyId] ON [CompanySuggestionPolicies] ([CompanyId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_EmployeeSuggestions_CompanyId_Category_SubmittedAtUtc] ON [EmployeeSuggestions] ([CompanyId], [Category], [SubmittedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_EmployeeSuggestions_CompanyId_Status_DecisionDueAtUtc] ON [EmployeeSuggestions] ([CompanyId], [Status], [DecisionDueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_EmployeeSuggestions_CompanyId_Status_ReviewDueAtUtc] ON [EmployeeSuggestions] ([CompanyId], [Status], [ReviewDueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_EmployeeSuggestions_CompanyId_Status_SubmittedAtUtc] ON [EmployeeSuggestions] ([CompanyId], [Status], [SubmittedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EmployeeSuggestions_CompanyId_TrackingCode] ON [EmployeeSuggestions] ([CompanyId], [TrackingCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SuggestionAttachments_CompanyId_StorageKey] ON [SuggestionAttachments] ([CompanyId], [StorageKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_SuggestionAttachments_CompanyId_SuggestionId_UploadedAtUtc] ON [SuggestionAttachments] ([CompanyId], [SuggestionId], [UploadedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SuggestionContributors_CompanyId_SuggestionId_UserId] ON [SuggestionContributors] ([CompanyId], [SuggestionId], [UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_SuggestionEffectivenessReviews_CompanyId_Status_DueAtUtc] ON [SuggestionEffectivenessReviews] ([CompanyId], [Status], [DueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SuggestionEffectivenessReviews_CompanyId_SuggestionId_ReviewPeriodMonths] ON [SuggestionEffectivenessReviews] ([CompanyId], [SuggestionId], [ReviewPeriodMonths]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE INDEX [IX_SuggestionEvents_CompanyId_SuggestionId_OccurredAtUtc] ON [SuggestionEvents] ([CompanyId], [SuggestionId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SuggestionReviewVotes_CompanyId_SuggestionId_ReviewerUserId] ON [SuggestionReviewVotes] ([CompanyId], [SuggestionId], [ReviewerUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211121627_AddEmployeeSuggestionWorkflowSelective'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211121627_AddEmployeeSuggestionWorkflowSelective', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211123051_AddUniqueSuggestionSlaReminderEventIndex'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SuggestionEvents_CompanyId_SuggestionId_EventType] ON [SuggestionEvents] ([CompanyId], [SuggestionId], [EventType]) WHERE [EventType] IN (''SlaReviewOverdueNotified'', ''SlaDecisionOverdueNotified'')');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211123051_AddUniqueSuggestionSlaReminderEventIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211123051_AddUniqueSuggestionSlaReminderEventIndex', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211123758_AddAnonymousSuggestionSubmissionFlag'
)
BEGIN
    ALTER TABLE [EmployeeSuggestions] ADD [IsAnonymousToReviewers] bit NOT NULL DEFAULT CAST(0 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211123758_AddAnonymousSuggestionSubmissionFlag'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211123758_AddAnonymousSuggestionSubmissionFlag', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD [PlanningLineId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD [PlanningRunId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionDemands] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [DemandNumber] nvarchar(48) NOT NULL,
        [ProductItemId] int NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [PlannedQuantity] decimal(18,6) NOT NULL,
        [DueAtUtc] datetime2 NOT NULL,
        [Priority] int NOT NULL,
        [Source] int NOT NULL,
        [SourceReference] nvarchar(100) NULL,
        [Status] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionDemands] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionDemands_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_ProductionDemands_Quantities] CHECK ([Quantity] > (0) AND [PlannedQuantity] >= (0) AND [PlannedQuantity] <= [Quantity] AND [Priority] BETWEEN 1 AND 5),
        CONSTRAINT [FK_ProductionDemands_InventoryItems_CompanyId_ProductItemId] FOREIGN KEY ([CompanyId], [ProductItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionMaterialReservations] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [ComponentItemId] int NOT NULL,
        [InventoryLotId] bigint NOT NULL,
        [WarehouseLocationId] int NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [Status] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ReservedAtUtc] datetime2 NOT NULL,
        [ReleasedAtUtc] datetime2 NULL,
        [ConsumedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_ProductionMaterialReservations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionMaterialReservations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_ProductionMaterialReservations_Quantity_Positive] CHECK ([Quantity] > (0)),
        CONSTRAINT [FK_ProductionMaterialReservations_InventoryItems_CompanyId_ComponentItemId] FOREIGN KEY ([CompanyId], [ComponentItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionMaterialReservations_InventoryLots_CompanyId_ComponentItemId_InventoryLotId] FOREIGN KEY ([CompanyId], [ComponentItemId], [InventoryLotId]) REFERENCES [InventoryLots] ([CompanyId], [InventoryItemId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionMaterialReservations_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionMaterialReservations_WarehouseLocations_CompanyId_WarehouseLocationId] FOREIGN KEY ([CompanyId], [WarehouseLocationId]) REFERENCES [WarehouseLocations] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionPlanningCalendarDays] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkDate] date NOT NULL,
        [IsWorkingDay] bit NOT NULL,
        [AvailableMinutes] decimal(12,2) NOT NULL,
        [ShiftPattern] nvarchar(80) NULL,
        [Notes] nvarchar(500) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionPlanningCalendarDays] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ProductionPlanningCalendarDays_Minutes] CHECK ([AvailableMinutes] >= (0) AND ([IsWorkingDay] = 1 OR [AvailableMinutes] = 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionPlanningRuns] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RunNumber] nvarchar(48) NOT NULL,
        [HorizonStartUtc] datetime2 NOT NULL,
        [HorizonEndUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [DemandCount] int NOT NULL,
        [TotalDemandQuantity] decimal(18,6) NOT NULL,
        [PlannedQuantity] decimal(18,6) NOT NULL,
        [MaterialShortageQuantity] decimal(18,6) NOT NULL,
        [CapacityOverloadMinutes] decimal(18,2) NOT NULL,
        [UnscheduledOperationCount] int NOT NULL,
        [MissingRoutingCount] int NOT NULL,
        [CalculationNotes] nvarchar(2000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CalculatedAtUtc] datetime2 NULL,
        [ApprovedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_ProductionPlanningRuns] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionPlanningRuns_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_ProductionPlanningRuns_Horizon] CHECK ([HorizonEndUtc] > [HorizonStartUtc])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionWorkCenters] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Location] nvarchar(300) NULL,
        [MinutesPerShift] decimal(8,2) NOT NULL,
        [ShiftsPerDay] int NOT NULL,
        [WorkingDaysPerWeek] int NOT NULL,
        [IsBottleneck] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionWorkCenters] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionWorkCenters_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_ProductionWorkCenters_Capacity] CHECK ([MinutesPerShift] > (0) AND [ShiftsPerDay] BETWEEN 1 AND 4 AND [WorkingDaysPerWeek] BETWEEN 1 AND 7)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionPlanningLines] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PlanningRunId] bigint NOT NULL,
        [DemandId] bigint NOT NULL,
        [ProductItemId] int NOT NULL,
        [BomId] int NOT NULL,
        [DemandQuantity] decimal(18,6) NOT NULL,
        [PlannedQuantity] decimal(18,6) NOT NULL,
        [AvailableFinishedQuantity] decimal(18,6) NOT NULL,
        [UnplannedQuantity] decimal(18,6) NOT NULL,
        [DueAtUtc] datetime2 NOT NULL,
        [PlannedStartUtc] datetime2 NOT NULL,
        [PlannedFinishUtc] datetime2 NOT NULL,
        [Priority] int NOT NULL,
        CONSTRAINT [PK_ProductionPlanningLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionPlanningLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProductionPlanningLines_InventoryItems_CompanyId_ProductItemId] FOREIGN KEY ([CompanyId], [ProductItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionPlanningLines_ProductionDemands_CompanyId_DemandId] FOREIGN KEY ([CompanyId], [DemandId]) REFERENCES [ProductionDemands] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionPlanningLines_ProductionPlanningRuns_CompanyId_PlanningRunId] FOREIGN KEY ([CompanyId], [PlanningRunId]) REFERENCES [ProductionPlanningRuns] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionRoutingOperations] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductItemId] int NOT NULL,
        [WorkCenterId] int NOT NULL,
        [OperationCode] nvarchar(32) NOT NULL,
        [OperationName] nvarchar(120) NOT NULL,
        [Sequence] int NOT NULL,
        [SetupMinutes] decimal(12,2) NOT NULL,
        [RunMinutesPerUnit] decimal(12,4) NOT NULL,
        [EffectiveFromUtc] datetime2 NOT NULL,
        [EffectiveToUtc] datetime2 NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_ProductionRoutingOperations] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_ProductionRoutingOperations_Times] CHECK ([SetupMinutes] >= (0) AND [RunMinutesPerUnit] > (0)),
        CONSTRAINT [FK_ProductionRoutingOperations_InventoryItems_CompanyId_ProductItemId] FOREIGN KEY ([CompanyId], [ProductItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionRoutingOperations_ProductionWorkCenters_CompanyId_WorkCenterId] FOREIGN KEY ([CompanyId], [WorkCenterId]) REFERENCES [ProductionWorkCenters] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionCapacityLoads] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PlanningRunId] bigint NOT NULL,
        [PlanningLineId] bigint NOT NULL,
        [WorkCenterId] int NOT NULL,
        [WorkDateUtc] datetime2 NOT NULL,
        [RequiredMinutes] decimal(12,2) NOT NULL,
        [AvailableMinutes] decimal(12,2) NOT NULL,
        [OverloadMinutes] decimal(12,2) NOT NULL,
        CONSTRAINT [PK_ProductionCapacityLoads] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionCapacityLoads_ProductionPlanningLines_CompanyId_PlanningLineId] FOREIGN KEY ([CompanyId], [PlanningLineId]) REFERENCES [ProductionPlanningLines] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductionCapacityLoads_ProductionPlanningRuns_CompanyId_PlanningRunId] FOREIGN KEY ([CompanyId], [PlanningRunId]) REFERENCES [ProductionPlanningRuns] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionCapacityLoads_ProductionWorkCenters_CompanyId_WorkCenterId] FOREIGN KEY ([CompanyId], [WorkCenterId]) REFERENCES [ProductionWorkCenters] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE TABLE [ProductionMaterialRequirements] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PlanningRunId] bigint NOT NULL,
        [PlanningLineId] bigint NOT NULL,
        [ParentProductItemId] int NOT NULL,
        [ComponentItemId] int NOT NULL,
        [BomId] int NOT NULL,
        [Level] int NOT NULL,
        [GrossRequirement] decimal(18,6) NOT NULL,
        [AvailableQuantity] decimal(18,6) NOT NULL,
        [NetRequirement] decimal(18,6) NOT NULL,
        [ScrapAllowanceQuantity] decimal(18,6) NOT NULL,
        [RequiredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionMaterialRequirements] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionMaterialRequirements_InventoryItems_CompanyId_ComponentItemId] FOREIGN KEY ([CompanyId], [ComponentItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionMaterialRequirements_ProductionPlanningLines_CompanyId_PlanningLineId] FOREIGN KEY ([CompanyId], [PlanningLineId]) REFERENCES [ProductionPlanningLines] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductionMaterialRequirements_ProductionPlanningRuns_CompanyId_PlanningRunId] FOREIGN KEY ([CompanyId], [PlanningRunId]) REFERENCES [ProductionPlanningRuns] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionOrders_CompanyId_PlanningLineId] ON [ProductionOrders] ([CompanyId], [PlanningLineId]) WHERE [PlanningLineId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionOrders_CompanyId_PlanningRunId] ON [ProductionOrders] ([CompanyId], [PlanningRunId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionCapacityLoads_CompanyId_PlanningLineId] ON [ProductionCapacityLoads] ([CompanyId], [PlanningLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionCapacityLoads_CompanyId_PlanningRunId_PlanningLineId_WorkCenterId_WorkDateUtc] ON [ProductionCapacityLoads] ([CompanyId], [PlanningRunId], [PlanningLineId], [WorkCenterId], [WorkDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionCapacityLoads_CompanyId_WorkCenterId] ON [ProductionCapacityLoads] ([CompanyId], [WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionDemands_CompanyId_DemandNumber] ON [ProductionDemands] ([CompanyId], [DemandNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionDemands_CompanyId_ProductItemId] ON [ProductionDemands] ([CompanyId], [ProductItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionDemands_CompanyId_Status_DueAtUtc_Priority] ON [ProductionDemands] ([CompanyId], [Status], [DueAtUtc], [Priority]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialRequirements_CompanyId_ComponentItemId] ON [ProductionMaterialRequirements] ([CompanyId], [ComponentItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialRequirements_CompanyId_PlanningLineId] ON [ProductionMaterialRequirements] ([CompanyId], [PlanningLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialRequirements_CompanyId_PlanningRunId_ComponentItemId_RequiredAtUtc] ON [ProductionMaterialRequirements] ([CompanyId], [PlanningRunId], [ComponentItemId], [RequiredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialReservations_CompanyId_ComponentItemId_InventoryLotId_WarehouseLocationId_Status] ON [ProductionMaterialReservations] ([CompanyId], [ComponentItemId], [InventoryLotId], [WarehouseLocationId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionMaterialReservations_CompanyId_ProductionOrderId_ComponentItemId_InventoryLotId_WarehouseLocationId] ON [ProductionMaterialReservations] ([CompanyId], [ProductionOrderId], [ComponentItemId], [InventoryLotId], [WarehouseLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialReservations_CompanyId_WarehouseLocationId] ON [ProductionMaterialReservations] ([CompanyId], [WarehouseLocationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionPlanningCalendarDays_CompanyId_WorkDate] ON [ProductionPlanningCalendarDays] ([CompanyId], [WorkDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionPlanningLines_CompanyId_DemandId] ON [ProductionPlanningLines] ([CompanyId], [DemandId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionPlanningLines_CompanyId_PlanningRunId_DemandId] ON [ProductionPlanningLines] ([CompanyId], [PlanningRunId], [DemandId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionPlanningLines_CompanyId_ProductItemId] ON [ProductionPlanningLines] ([CompanyId], [ProductItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionPlanningRuns_CompanyId_RunNumber] ON [ProductionPlanningRuns] ([CompanyId], [RunNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionPlanningRuns_CompanyId_Status_HorizonStartUtc_HorizonEndUtc] ON [ProductionPlanningRuns] ([CompanyId], [Status], [HorizonStartUtc], [HorizonEndUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionRoutingOperations_CompanyId_ProductItemId_Sequence_EffectiveFromUtc] ON [ProductionRoutingOperations] ([CompanyId], [ProductItemId], [Sequence], [EffectiveFromUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE INDEX [IX_ProductionRoutingOperations_CompanyId_WorkCenterId] ON [ProductionRoutingOperations] ([CompanyId], [WorkCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionWorkCenters_CompanyId_Code] ON [ProductionWorkCenters] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD CONSTRAINT [FK_ProductionOrders_ProductionPlanningLines_CompanyId_PlanningLineId] FOREIGN KEY ([CompanyId], [PlanningLineId]) REFERENCES [ProductionPlanningLines] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    ALTER TABLE [ProductionOrders] ADD CONSTRAINT [FK_ProductionOrders_ProductionPlanningRuns_CompanyId_PlanningRunId] FOREIGN KEY ([CompanyId], [PlanningRunId]) REFERENCES [ProductionPlanningRuns] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184046_AddProductionPlanningG7'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211184046_AddProductionPlanningG7', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211184114_AddProductionMaterialReservationsG7'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211184114_AddProductionMaterialReservationsG7', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211190420_AddReservationAvailabilityIndexG7'
)
BEGIN
    CREATE INDEX [IX_ProductionMaterialReservations_CompanyId_InventoryLotId_WarehouseLocationId_Status] ON [ProductionMaterialReservations] ([CompanyId], [InventoryLotId], [WarehouseLocationId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211190420_AddReservationAvailabilityIndexG7'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211190420_AddReservationAvailabilityIndexG7', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211194930_AddCompanyIntegrationConnections'
)
BEGIN
    CREATE TABLE [CompanyIntegrationConnections] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Kind] int NOT NULL,
        [Host] nvarchar(255) NOT NULL,
        [Port] int NOT NULL,
        [UseTls] bit NOT NULL,
        [BaseDistinguishedName] nvarchar(512) NULL,
        [UserPrincipalSuffix] nvarchar(255) NULL,
        [EndpointUrl] nvarchar(1200) NULL,
        [AuthMode] int NOT NULL,
        [ProtectedSecret] nvarchar(4000) NULL,
        [IsEnabled] bit NOT NULL,
        [LastTestedAtUtc] datetime2 NULL,
        [LastTestSucceeded] bit NULL,
        [LastTestSummary] nvarchar(600) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CompanyIntegrationConnections] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CompanyIntegrationConnections_Port] CHECK ([Port] >= (1) AND [Port] <= (65535)),
        CONSTRAINT [FK_CompanyIntegrationConnections_Companies_CompanyId] FOREIGN KEY ([CompanyId]) REFERENCES [Companies] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211194930_AddCompanyIntegrationConnections'
)
BEGIN
    CREATE INDEX [IX_CompanyIntegrationConnections_CompanyId_Kind_IsEnabled] ON [CompanyIntegrationConnections] ([CompanyId], [Kind], [IsEnabled]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211194930_AddCompanyIntegrationConnections'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CompanyIntegrationConnections_CompanyId_Name] ON [CompanyIntegrationConnections] ([CompanyId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261211194930_AddCompanyIntegrationConnections'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261211194930_AddCompanyIntegrationConnections', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE TABLE [MaintenanceRootCauseAnalyses] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderId] bigint NOT NULL,
        [AnalysisNumber] nvarchar(40) NOT NULL,
        [Methodology] nvarchar(160) NOT NULL,
        [ProblemStatement] nvarchar(2000) NOT NULL,
        [EvidenceSummary] nvarchar(3000) NOT NULL,
        [RootCause] nvarchar(3000) NOT NULL,
        [ContributingFactors] nvarchar(2000) NULL,
        [ContainmentAction] nvarchar(2000) NULL,
        [Status] int NOT NULL,
        [AnalystUserId] nvarchar(450) NOT NULL,
        [ReviewedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ReviewedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_MaintenanceRootCauseAnalyses] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MaintenanceRootCauseAnalyses_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_MaintenanceRootCauseAnalyses_MaintenanceWorkOrders_CompanyId_WorkOrderId] FOREIGN KEY ([CompanyId], [WorkOrderId]) REFERENCES [MaintenanceWorkOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE TABLE [MaintenanceCapaActions] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderId] bigint NOT NULL,
        [RcaId] bigint NOT NULL,
        [ActionNumber] nvarchar(40) NOT NULL,
        [ActionType] nvarchar(20) NOT NULL,
        [ActionDescription] nvarchar(2000) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [DueAtUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [CompletionEvidence] nvarchar(2000) NULL,
        [EffectivenessCriteria] nvarchar(2000) NULL,
        [EffectivenessEvidence] nvarchar(2000) NULL,
        [EffectivenessReviewedByUserId] nvarchar(450) NULL,
        [CompletedAtUtc] datetime2 NULL,
        [EffectivenessReviewedAtUtc] datetime2 NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenanceCapaActions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MaintenanceCapaActions_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_MaintenanceCapaActions_MaintenanceRootCauseAnalyses_CompanyId_RcaId] FOREIGN KEY ([CompanyId], [RcaId]) REFERENCES [MaintenanceRootCauseAnalyses] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_MaintenanceCapaActions_MaintenanceWorkOrders_CompanyId_WorkOrderId] FOREIGN KEY ([CompanyId], [WorkOrderId]) REFERENCES [MaintenanceWorkOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceCapaActions_CompanyId_ActionNumber] ON [MaintenanceCapaActions] ([CompanyId], [ActionNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE INDEX [IX_MaintenanceCapaActions_CompanyId_RcaId] ON [MaintenanceCapaActions] ([CompanyId], [RcaId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE INDEX [IX_MaintenanceCapaActions_CompanyId_Status_DueAtUtc] ON [MaintenanceCapaActions] ([CompanyId], [Status], [DueAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE INDEX [IX_MaintenanceCapaActions_CompanyId_WorkOrderId] ON [MaintenanceCapaActions] ([CompanyId], [WorkOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceRootCauseAnalyses_CompanyId_AnalysisNumber] ON [MaintenanceRootCauseAnalyses] ([CompanyId], [AnalysisNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    CREATE INDEX [IX_MaintenanceRootCauseAnalyses_CompanyId_WorkOrderId] ON [MaintenanceRootCauseAnalyses] ([CompanyId], [WorkOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121308_MaintenanceRcaCapaWorkflow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212121308_MaintenanceRcaCapaWorkflow', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121918_MaintenanceReturnToServiceGate'
)
BEGIN
    CREATE TABLE [MaintenanceReturnToServices] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderId] bigint NOT NULL,
        [ReleaseNumber] nvarchar(40) NOT NULL,
        [InspectionResult] nvarchar(2000) NOT NULL,
        [SafetyVerification] nvarchar(2000) NOT NULL,
        [FunctionalTestResult] nvarchar(2000) NOT NULL,
        [ProductionAcceptance] nvarchar(2000) NULL,
        [RestrictionsOrConditions] nvarchar(2000) NULL,
        [Status] int NOT NULL,
        [RequestedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ApprovedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_MaintenanceReturnToServices] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_MaintenanceReturnToServices_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_MaintenanceReturnToServices_MaintenanceWorkOrders_CompanyId_WorkOrderId] FOREIGN KEY ([CompanyId], [WorkOrderId]) REFERENCES [MaintenanceWorkOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121918_MaintenanceReturnToServiceGate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_MaintenanceReturnToServices_CompanyId_ReleaseNumber] ON [MaintenanceReturnToServices] ([CompanyId], [ReleaseNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121918_MaintenanceReturnToServiceGate'
)
BEGIN
    CREATE INDEX [IX_MaintenanceReturnToServices_CompanyId_Status_CreatedAtUtc] ON [MaintenanceReturnToServices] ([CompanyId], [Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121918_MaintenanceReturnToServiceGate'
)
BEGIN
    CREATE INDEX [IX_MaintenanceReturnToServices_CompanyId_WorkOrderId] ON [MaintenanceReturnToServices] ([CompanyId], [WorkOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212121918_MaintenanceReturnToServiceGate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212121918_MaintenanceReturnToServiceGate', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125358_MaintenanceLaborDowntimeEntries'
)
BEGIN
    CREATE TABLE [MaintenanceDowntimeEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderId] bigint NOT NULL,
        [Reason] nvarchar(160) NOT NULL,
        [DowntimeCategory] nvarchar(30) NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [EndedAtUtc] datetime2 NOT NULL,
        [DowntimeMinutes] decimal(12,2) NOT NULL,
        [ProductionImpactMinutes] decimal(12,2) NOT NULL,
        [RatePerMinuteSnapshot] decimal(18,6) NOT NULL,
        [CostAmount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenanceDowntimeEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceDowntimeEvents_MaintenanceWorkOrders_CompanyId_WorkOrderId] FOREIGN KEY ([CompanyId], [WorkOrderId]) REFERENCES [MaintenanceWorkOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125358_MaintenanceLaborDowntimeEntries'
)
BEGIN
    CREATE TABLE [MaintenanceWorkOrderLaborEntries] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [WorkOrderId] bigint NOT NULL,
        [EmployeeUserId] nvarchar(450) NOT NULL,
        [Activity] nvarchar(120) NOT NULL,
        [Minutes] decimal(12,2) NOT NULL,
        [RatePerMinuteSnapshot] decimal(18,6) NOT NULL,
        [CostAmount] decimal(18,2) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [StartedAtUtc] datetime2 NOT NULL,
        [EndedAtUtc] datetime2 NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_MaintenanceWorkOrderLaborEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_MaintenanceWorkOrderLaborEntries_MaintenanceWorkOrders_CompanyId_WorkOrderId] FOREIGN KEY ([CompanyId], [WorkOrderId]) REFERENCES [MaintenanceWorkOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125358_MaintenanceLaborDowntimeEntries'
)
BEGIN
    CREATE INDEX [IX_MaintenanceDowntimeEvents_CompanyId_WorkOrderId_StartedAtUtc] ON [MaintenanceDowntimeEvents] ([CompanyId], [WorkOrderId], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125358_MaintenanceLaborDowntimeEntries'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrderLaborEntries_CompanyId_WorkOrderId_StartedAtUtc] ON [MaintenanceWorkOrderLaborEntries] ([CompanyId], [WorkOrderId], [StartedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212125358_MaintenanceLaborDowntimeEntries'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212125358_MaintenanceLaborDowntimeEntries', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212143621_LinkMaintenanceAssetsToProductionWorkCenters'
)
BEGIN
    ALTER TABLE [ProductionWorkCenters] ADD [MaintenanceAssetId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212143621_LinkMaintenanceAssetsToProductionWorkCenters'
)
BEGIN
    ALTER TABLE [MaintenanceAssets] ADD [OperationalStatus] int NOT NULL DEFAULT 1;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212143621_LinkMaintenanceAssetsToProductionWorkCenters'
)
BEGIN
    CREATE INDEX [IX_ProductionWorkCenters_CompanyId_MaintenanceAssetId] ON [ProductionWorkCenters] ([CompanyId], [MaintenanceAssetId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212143621_LinkMaintenanceAssetsToProductionWorkCenters'
)
BEGIN
    ALTER TABLE [ProductionWorkCenters] ADD CONSTRAINT [FK_ProductionWorkCenters_MaintenanceAssets_CompanyId_MaintenanceAssetId] FOREIGN KEY ([CompanyId], [MaintenanceAssetId]) REFERENCES [MaintenanceAssets] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212143621_LinkMaintenanceAssetsToProductionWorkCenters'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212143621_LinkMaintenanceAssetsToProductionWorkCenters', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE TABLE [ProcurementSuppliers] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SupplierCode] nvarchar(40) NOT NULL,
        [LegalName] nvarchar(200) NOT NULL,
        [NationalId] nvarchar(32) NULL,
        [EconomicCode] nvarchar(32) NULL,
        [ContactName] nvarchar(160) NULL,
        [Phone] nvarchar(40) NULL,
        [Email] nvarchar(160) NULL,
        [Address] nvarchar(1000) NULL,
        [PaymentTerms] nvarchar(1000) NULL,
        [Notes] nvarchar(2000) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_ProcurementSuppliers] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementSuppliers_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE TABLE [PurchaseRequests] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RequestNumber] nvarchar(48) NOT NULL,
        [RequesterUserId] nvarchar(450) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [Purpose] nvarchar(300) NOT NULL,
        [Justification] nvarchar(2000) NULL,
        [CostCenterCode] nvarchar(40) NULL,
        [RequiredByDate] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [RejectedAtUtc] datetime2 NULL,
        [ReviewedByUserId] nvarchar(450) NULL,
        [ReviewComment] nvarchar(1000) NULL,
        CONSTRAINT [PK_PurchaseRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PurchaseRequests_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE TABLE [PurchaseRequestLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PurchaseRequestId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [InventoryItemId] int NULL,
        [ItemDescription] nvarchar(240) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [RequestedQuantity] decimal(18,6) NOT NULL,
        [EstimatedUnitPrice] decimal(18,6) NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TechnicalSpecification] nvarchar(1000) NULL,
        [SpecificationRevision] nvarchar(80) NULL,
        CONSTRAINT [PK_PurchaseRequestLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PurchaseRequestLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PurchaseRequestLines_InventoryItems_CompanyId_InventoryItemId] FOREIGN KEY ([CompanyId], [InventoryItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseRequestLines_PurchaseRequests_CompanyId_PurchaseRequestId] FOREIGN KEY ([CompanyId], [PurchaseRequestId]) REFERENCES [PurchaseRequests] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE INDEX [IX_ProcurementSuppliers_CompanyId_NationalId] ON [ProcurementSuppliers] ([CompanyId], [NationalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementSuppliers_CompanyId_SupplierCode] ON [ProcurementSuppliers] ([CompanyId], [SupplierCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE INDEX [IX_PurchaseRequestLines_CompanyId_InventoryItemId] ON [PurchaseRequestLines] ([CompanyId], [InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseRequestLines_CompanyId_PurchaseRequestId_LineNumber] ON [PurchaseRequestLines] ([CompanyId], [PurchaseRequestId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseRequests_CompanyId_RequestNumber] ON [PurchaseRequests] ([CompanyId], [RequestNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    CREATE INDEX [IX_PurchaseRequests_CompanyId_Status_RequiredByDate] ON [PurchaseRequests] ([CompanyId], [Status], [RequiredByDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212151432_AddProcurementSupplierAndPurchaseRequests'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212151432_AddProcurementSupplierAndPurchaseRequests', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE TABLE [ProcurementRfqs] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RfqNumber] nvarchar(48) NOT NULL,
        [PurchaseRequestId] int NOT NULL,
        [IssuedAtUtc] datetime2 NOT NULL,
        [ClosingAtUtc] datetime2 NOT NULL,
        [Status] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [EvaluatedByUserId] nvarchar(450) NULL,
        [EvaluatedAtUtc] datetime2 NULL,
        [EvaluationComment] nvarchar(1000) NULL,
        CONSTRAINT [PK_ProcurementRfqs] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementRfqs_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementRfqs_PurchaseRequests_CompanyId_PurchaseRequestId] FOREIGN KEY ([CompanyId], [PurchaseRequestId]) REFERENCES [PurchaseRequests] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE TABLE [ProcurementQuotations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RfqId] int NOT NULL,
        [SupplierId] int NOT NULL,
        [QuotationNumber] nvarchar(80) NOT NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [ValidUntilUtc] datetime2 NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Status] int NOT NULL,
        [Notes] nvarchar(2000) NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProcurementQuotations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementQuotations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementQuotations_ProcurementRfqs_CompanyId_RfqId] FOREIGN KEY ([CompanyId], [RfqId]) REFERENCES [ProcurementRfqs] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProcurementQuotations_ProcurementSuppliers_CompanyId_SupplierId] FOREIGN KEY ([CompanyId], [SupplierId]) REFERENCES [ProcurementSuppliers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE TABLE [ProcurementRfqInvitations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [RfqId] int NOT NULL,
        [SupplierId] int NOT NULL,
        [InvitedAtUtc] datetime2 NOT NULL,
        [InvitedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_ProcurementRfqInvitations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementRfqInvitations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementRfqInvitations_ProcurementRfqs_CompanyId_RfqId] FOREIGN KEY ([CompanyId], [RfqId]) REFERENCES [ProcurementRfqs] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProcurementRfqInvitations_ProcurementSuppliers_CompanyId_SupplierId] FOREIGN KEY ([CompanyId], [SupplierId]) REFERENCES [ProcurementSuppliers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE TABLE [ProcurementQuotationLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [PurchaseRequestLineId] int NOT NULL,
        [UnitPrice] decimal(18,6) NOT NULL,
        [DiscountAmount] decimal(18,6) NULL,
        [TaxAmount] decimal(18,6) NULL,
        [LeadTimeDays] decimal(10,2) NOT NULL,
        [TechnicalDeviation] nvarchar(1000) NULL,
        CONSTRAINT [PK_ProcurementQuotationLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementQuotationLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementQuotationLines_ProcurementQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [ProcurementQuotations] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProcurementQuotationLines_PurchaseRequestLines_CompanyId_PurchaseRequestLineId] FOREIGN KEY ([CompanyId], [PurchaseRequestLineId]) REFERENCES [PurchaseRequestLines] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE INDEX [IX_ProcurementQuotationLines_CompanyId_PurchaseRequestLineId] ON [ProcurementQuotationLines] ([CompanyId], [PurchaseRequestLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementQuotationLines_CompanyId_QuotationId_PurchaseRequestLineId] ON [ProcurementQuotationLines] ([CompanyId], [QuotationId], [PurchaseRequestLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementQuotations_CompanyId_RfqId_SupplierId] ON [ProcurementQuotations] ([CompanyId], [RfqId], [SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE INDEX [IX_ProcurementQuotations_CompanyId_SupplierId] ON [ProcurementQuotations] ([CompanyId], [SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementRfqInvitations_CompanyId_RfqId_SupplierId] ON [ProcurementRfqInvitations] ([CompanyId], [RfqId], [SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE INDEX [IX_ProcurementRfqInvitations_CompanyId_SupplierId] ON [ProcurementRfqInvitations] ([CompanyId], [SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementRfqs_CompanyId_PurchaseRequestId] ON [ProcurementRfqs] ([CompanyId], [PurchaseRequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementRfqs_CompanyId_RfqNumber] ON [ProcurementRfqs] ([CompanyId], [RfqNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212161212_AddProcurementRfqAndQuotations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212161212_AddProcurementRfqAndQuotations', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE TABLE [PurchaseOrders] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [OrderNumber] nvarchar(48) NOT NULL,
        [RfqId] int NOT NULL,
        [QuotationId] int NOT NULL,
        [SupplierId] int NOT NULL,
        [PurchaseRequestId] int NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [IssuedAtUtc] datetime2 NULL,
        [IssuedByUserId] nvarchar(450) NULL,
        [ExpectedDeliveryAtUtc] datetime2 NULL,
        [TermsAndConditions] nvarchar(2000) NULL,
        CONSTRAINT [PK_PurchaseOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PurchaseOrders_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PurchaseOrders_ProcurementQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [ProcurementQuotations] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrders_ProcurementRfqs_CompanyId_RfqId] FOREIGN KEY ([CompanyId], [RfqId]) REFERENCES [ProcurementRfqs] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrders_ProcurementSuppliers_CompanyId_SupplierId] FOREIGN KEY ([CompanyId], [SupplierId]) REFERENCES [ProcurementSuppliers] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrders_PurchaseRequests_CompanyId_PurchaseRequestId] FOREIGN KEY ([CompanyId], [PurchaseRequestId]) REFERENCES [PurchaseRequests] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE TABLE [PurchaseOrderLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PurchaseOrderId] int NOT NULL,
        [PurchaseRequestLineId] int NOT NULL,
        [QuotationLineId] int NOT NULL,
        [InventoryItemId] int NULL,
        [ItemDescription] nvarchar(240) NOT NULL,
        [Unit] nvarchar(30) NOT NULL,
        [OrderedQuantity] decimal(18,6) NOT NULL,
        [ReceivedQuantity] decimal(18,6) NOT NULL,
        [UnitPrice] decimal(18,6) NOT NULL,
        [DiscountAmount] decimal(18,6) NOT NULL,
        [TaxAmount] decimal(18,6) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TechnicalSpecification] nvarchar(1000) NULL,
        [SpecificationRevision] nvarchar(80) NULL,
        CONSTRAINT [PK_PurchaseOrderLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PurchaseOrderLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_PurchaseOrderLines_InventoryItems_CompanyId_InventoryItemId] FOREIGN KEY ([CompanyId], [InventoryItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrderLines_ProcurementQuotationLines_CompanyId_QuotationLineId] FOREIGN KEY ([CompanyId], [QuotationLineId]) REFERENCES [ProcurementQuotationLines] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PurchaseOrderLines_PurchaseOrders_CompanyId_PurchaseOrderId] FOREIGN KEY ([CompanyId], [PurchaseOrderId]) REFERENCES [PurchaseOrders] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PurchaseOrderLines_PurchaseRequestLines_CompanyId_PurchaseRequestLineId] FOREIGN KEY ([CompanyId], [PurchaseRequestLineId]) REFERENCES [PurchaseRequestLines] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderLines_CompanyId_InventoryItemId] ON [PurchaseOrderLines] ([CompanyId], [InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseOrderLines_CompanyId_PurchaseOrderId_PurchaseRequestLineId] ON [PurchaseOrderLines] ([CompanyId], [PurchaseOrderId], [PurchaseRequestLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderLines_CompanyId_PurchaseRequestLineId] ON [PurchaseOrderLines] ([CompanyId], [PurchaseRequestLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrderLines_CompanyId_QuotationLineId] ON [PurchaseOrderLines] ([CompanyId], [QuotationLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PurchaseOrders_CompanyId_OrderNumber] ON [PurchaseOrders] ([CompanyId], [OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_CompanyId_PurchaseRequestId] ON [PurchaseOrders] ([CompanyId], [PurchaseRequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_CompanyId_QuotationId] ON [PurchaseOrders] ([CompanyId], [QuotationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_CompanyId_RfqId] ON [PurchaseOrders] ([CompanyId], [RfqId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_CompanyId_Status_CreatedAtUtc] ON [PurchaseOrders] ([CompanyId], [Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    CREATE INDEX [IX_PurchaseOrders_CompanyId_SupplierId] ON [PurchaseOrders] ([CompanyId], [SupplierId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163110_AddProcurementPurchaseOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212163110_AddProcurementPurchaseOrders', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE TABLE [ProcurementGoodsReceipts] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ReceiptNumber] nvarchar(48) NOT NULL,
        [PurchaseOrderId] int NOT NULL,
        [SupplierDeliveryNote] nvarchar(80) NULL,
        [ReceivedAtUtc] datetime2 NOT NULL,
        [ReceivedByUserId] nvarchar(450) NOT NULL,
        [Status] int NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_ProcurementGoodsReceipts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementGoodsReceipts_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementGoodsReceipts_PurchaseOrders_CompanyId_PurchaseOrderId] FOREIGN KEY ([CompanyId], [PurchaseOrderId]) REFERENCES [PurchaseOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE TABLE [ProcurementGoodsReceiptLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ReceiptId] int NOT NULL,
        [PurchaseOrderLineId] int NOT NULL,
        [InventoryItemId] int NOT NULL,
        [InventoryLotId] bigint NOT NULL,
        [InventoryMovementId] bigint NOT NULL,
        [Quantity] decimal(18,6) NOT NULL,
        [UnitCost] decimal(18,6) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        CONSTRAINT [PK_ProcurementGoodsReceiptLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementGoodsReceiptLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementGoodsReceiptLines_InventoryLots_CompanyId_InventoryItemId_InventoryLotId] FOREIGN KEY ([CompanyId], [InventoryItemId], [InventoryLotId]) REFERENCES [InventoryLots] ([CompanyId], [InventoryItemId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProcurementGoodsReceiptLines_InventoryMovements_CompanyId_InventoryMovementId] FOREIGN KEY ([CompanyId], [InventoryMovementId]) REFERENCES [InventoryMovements] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProcurementGoodsReceiptLines_ProcurementGoodsReceipts_CompanyId_ReceiptId] FOREIGN KEY ([CompanyId], [ReceiptId]) REFERENCES [ProcurementGoodsReceipts] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProcurementGoodsReceiptLines_PurchaseOrderLines_CompanyId_PurchaseOrderLineId] FOREIGN KEY ([CompanyId], [PurchaseOrderLineId]) REFERENCES [PurchaseOrderLines] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE INDEX [IX_ProcurementGoodsReceiptLines_CompanyId_InventoryItemId_InventoryLotId] ON [ProcurementGoodsReceiptLines] ([CompanyId], [InventoryItemId], [InventoryLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE INDEX [IX_ProcurementGoodsReceiptLines_CompanyId_InventoryMovementId] ON [ProcurementGoodsReceiptLines] ([CompanyId], [InventoryMovementId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE INDEX [IX_ProcurementGoodsReceiptLines_CompanyId_PurchaseOrderLineId] ON [ProcurementGoodsReceiptLines] ([CompanyId], [PurchaseOrderLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementGoodsReceiptLines_CompanyId_ReceiptId_PurchaseOrderLineId] ON [ProcurementGoodsReceiptLines] ([CompanyId], [ReceiptId], [PurchaseOrderLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE INDEX [IX_ProcurementGoodsReceipts_CompanyId_PurchaseOrderId_ReceivedAtUtc] ON [ProcurementGoodsReceipts] ([CompanyId], [PurchaseOrderId], [ReceivedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementGoodsReceipts_CompanyId_ReceiptNumber] ON [ProcurementGoodsReceipts] ([CompanyId], [ReceiptNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212163954_AddProcurementGoodsReceipts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212163954_AddProcurementGoodsReceipts', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212164354_AddProcurementServiceAcceptance'
)
BEGIN
    CREATE TABLE [ProcurementServiceAcceptances] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PurchaseOrderLineId] int NOT NULL,
        [AcceptedByUserId] nvarchar(450) NOT NULL,
        [AcceptedAtUtc] datetime2 NOT NULL,
        [AcceptanceEvidence] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_ProcurementServiceAcceptances] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProcurementServiceAcceptances_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProcurementServiceAcceptances_PurchaseOrderLines_CompanyId_PurchaseOrderLineId] FOREIGN KEY ([CompanyId], [PurchaseOrderLineId]) REFERENCES [PurchaseOrderLines] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212164354_AddProcurementServiceAcceptance'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProcurementServiceAcceptances_CompanyId_PurchaseOrderLineId] ON [ProcurementServiceAcceptances] ([CompanyId], [PurchaseOrderLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212164354_AddProcurementServiceAcceptance'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212164354_AddProcurementServiceAcceptance', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    CREATE TABLE [SupplierInvoices] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SupplierId] int NOT NULL,
        [PurchaseOrderId] int NOT NULL,
        [SupplierInvoiceNumber] nvarchar(80) NOT NULL,
        [InvoiceDateUtc] datetime2 NOT NULL,
        [DueDateUtc] datetime2 NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Status] int NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountTotal] decimal(18,2) NOT NULL,
        [TaxTotal] decimal(18,2) NOT NULL,
        [TotalAmount] decimal(18,2) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [RecordedAtUtc] datetime2 NOT NULL,
        [MatchedAtUtc] datetime2 NULL,
        [MatchSummary] nvarchar(2000) NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovalComment] nvarchar(1000) NULL,
        CONSTRAINT [PK_SupplierInvoices] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SupplierInvoices_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_SupplierInvoices_ProcurementSuppliers_CompanyId_SupplierId] FOREIGN KEY ([CompanyId], [SupplierId]) REFERENCES [ProcurementSuppliers] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SupplierInvoices_PurchaseOrders_CompanyId_PurchaseOrderId] FOREIGN KEY ([CompanyId], [PurchaseOrderId]) REFERENCES [PurchaseOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    CREATE TABLE [SupplierInvoiceLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SupplierInvoiceId] int NOT NULL,
        [PurchaseOrderLineId] int NOT NULL,
        [InvoicedQuantity] decimal(18,6) NOT NULL,
        [UnitPrice] decimal(18,6) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_SupplierInvoiceLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SupplierInvoiceLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_SupplierInvoiceLines_PurchaseOrderLines_CompanyId_PurchaseOrderLineId] FOREIGN KEY ([CompanyId], [PurchaseOrderLineId]) REFERENCES [PurchaseOrderLines] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SupplierInvoiceLines_SupplierInvoices_CompanyId_SupplierInvoiceId] FOREIGN KEY ([CompanyId], [SupplierInvoiceId]) REFERENCES [SupplierInvoices] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    CREATE INDEX [IX_SupplierInvoiceLines_CompanyId_PurchaseOrderLineId] ON [SupplierInvoiceLines] ([CompanyId], [PurchaseOrderLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SupplierInvoiceLines_CompanyId_SupplierInvoiceId_PurchaseOrderLineId] ON [SupplierInvoiceLines] ([CompanyId], [SupplierInvoiceId], [PurchaseOrderLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    CREATE INDEX [IX_SupplierInvoices_CompanyId_PurchaseOrderId_Status_InvoiceDateUtc] ON [SupplierInvoices] ([CompanyId], [PurchaseOrderId], [Status], [InvoiceDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber] ON [SupplierInvoices] ([CompanyId], [SupplierId], [SupplierInvoiceNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212170804_AddSupplierInvoiceThreeWayMatch'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212170804_AddSupplierInvoiceThreeWayMatch', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212171202_AddSupplierInvoiceDisputeReview'
)
BEGIN
    DROP INDEX [IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber] ON [SupplierInvoices];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212171202_AddSupplierInvoiceDisputeReview'
)
BEGIN
    ALTER TABLE [SupplierInvoices] ADD [RejectedAtUtc] datetime2 NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212171202_AddSupplierInvoiceDisputeReview'
)
BEGIN
    ALTER TABLE [SupplierInvoices] ADD [RejectedByUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212171202_AddSupplierInvoiceDisputeReview'
)
BEGIN
    ALTER TABLE [SupplierInvoices] ADD [RejectionReason] nvarchar(1000) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212171202_AddSupplierInvoiceDisputeReview'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber] ON [SupplierInvoices] ([CompanyId], [SupplierId], [SupplierInvoiceNumber]) WHERE [Status] <> 4');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212171202_AddSupplierInvoiceDisputeReview'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212171202_AddSupplierInvoiceDisputeReview', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    CREATE TABLE [SupplierPayments] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [PaymentNumber] nvarchar(48) NOT NULL,
        [SupplierId] int NOT NULL,
        [PaymentDateUtc] datetime2 NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [PaymentMethod] nvarchar(40) NOT NULL,
        [BankReference] nvarchar(120) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [ApprovalComment] nvarchar(1000) NULL,
        [RejectedByUserId] nvarchar(450) NULL,
        [RejectedAtUtc] datetime2 NULL,
        [RejectionReason] nvarchar(1000) NULL,
        [PostedByUserId] nvarchar(450) NULL,
        [PostedAtUtc] datetime2 NULL,
        [ExternalTransactionReference] nvarchar(120) NULL,
        CONSTRAINT [PK_SupplierPayments] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SupplierPayments_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_SupplierPayments_ProcurementSuppliers_CompanyId_SupplierId] FOREIGN KEY ([CompanyId], [SupplierId]) REFERENCES [ProcurementSuppliers] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    CREATE TABLE [SupplierPaymentAllocations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SupplierPaymentId] int NOT NULL,
        [SupplierInvoiceId] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_SupplierPaymentAllocations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SupplierPaymentAllocations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_SupplierPaymentAllocations_SupplierInvoices_CompanyId_SupplierInvoiceId] FOREIGN KEY ([CompanyId], [SupplierInvoiceId]) REFERENCES [SupplierInvoices] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SupplierPaymentAllocations_SupplierPayments_CompanyId_SupplierPaymentId] FOREIGN KEY ([CompanyId], [SupplierPaymentId]) REFERENCES [SupplierPayments] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    CREATE INDEX [IX_SupplierPaymentAllocations_CompanyId_SupplierInvoiceId] ON [SupplierPaymentAllocations] ([CompanyId], [SupplierInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SupplierPaymentAllocations_CompanyId_SupplierPaymentId_SupplierInvoiceId] ON [SupplierPaymentAllocations] ([CompanyId], [SupplierPaymentId], [SupplierInvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SupplierPayments_CompanyId_PaymentNumber] ON [SupplierPayments] ([CompanyId], [PaymentNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    CREATE INDEX [IX_SupplierPayments_CompanyId_SupplierId_Status_PaymentDateUtc] ON [SupplierPayments] ([CompanyId], [SupplierId], [Status], [PaymentDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212174933_AddSupplierPaymentWorkflow'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212174933_AddSupplierPaymentWorkflow', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD [SourceMaintenanceDowntimeEventId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD [SourceMaintenanceLaborEntryId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD [ProductionOrderId] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrderLaborEntries] ADD CONSTRAINT [AK_MaintenanceWorkOrderLaborEntries_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [MaintenanceDowntimeEvents] ADD CONSTRAINT [AK_MaintenanceDowntimeEvents_CompanyId_Id] UNIQUE ([CompanyId], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionCostEntries_CompanyId_SourceMaintenanceDowntimeEventId] ON [ProductionCostEntries] ([CompanyId], [SourceMaintenanceDowntimeEventId]) WHERE [SourceMaintenanceDowntimeEventId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductionCostEntries_CompanyId_SourceMaintenanceLaborEntryId] ON [ProductionCostEntries] ([CompanyId], [SourceMaintenanceLaborEntryId]) WHERE [SourceMaintenanceLaborEntryId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    CREATE INDEX [IX_MaintenanceWorkOrders_CompanyId_ProductionOrderId_Status] ON [MaintenanceWorkOrders] ([CompanyId], [ProductionOrderId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [MaintenanceWorkOrders] ADD CONSTRAINT [FK_MaintenanceWorkOrders_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD CONSTRAINT [FK_ProductionCostEntries_MaintenanceDowntimeEvents_CompanyId_SourceMaintenanceDowntimeEventId] FOREIGN KEY ([CompanyId], [SourceMaintenanceDowntimeEventId]) REFERENCES [MaintenanceDowntimeEvents] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    ALTER TABLE [ProductionCostEntries] ADD CONSTRAINT [FK_ProductionCostEntries_MaintenanceWorkOrderLaborEntries_CompanyId_SourceMaintenanceLaborEntryId] FOREIGN KEY ([CompanyId], [SourceMaintenanceLaborEntryId]) REFERENCES [MaintenanceWorkOrderLaborEntries] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261212182910_LinkMaintenanceCostsToProductionOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261212182910_LinkMaintenanceCostsToProductionOrders', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceAccounts] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Level] int NOT NULL,
        [AccountType] int NOT NULL,
        [Nature] int NOT NULL,
        [ParentAccountId] int NULL,
        [IsPosting] bit NOT NULL,
        [IsActive] bit NOT NULL,
        [CurrencyCode] nvarchar(3) NULL,
        [Description] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceAccounts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceAccounts_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceAccounts_FinanceAccounts_CompanyId_ParentAccountId] FOREIGN KEY ([CompanyId], [ParentAccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceAuditEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [EntityType] nvarchar(80) NOT NULL,
        [EntityId] nvarchar(80) NOT NULL,
        [ActionKey] nvarchar(40) NOT NULL,
        [PreviousValue] nvarchar(4000) NULL,
        [NewValue] nvarchar(4000) NULL,
        [UserId] nvarchar(450) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceAuditEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceAuditEvents_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceCostCenters] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [Name] nvarchar(160) NOT NULL,
        [ParentCostCenterId] int NULL,
        [IsActive] bit NOT NULL,
        [ManagerUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_FinanceCostCenters] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceCostCenters_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceCostCenters_FinanceCostCenters_CompanyId_ParentCostCenterId] FOREIGN KEY ([CompanyId], [ParentCostCenterId]) REFERENCES [FinanceCostCenters] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceExchangeRates] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [EffectiveDate] date NOT NULL,
        [RateToBase] decimal(19,8) NOT NULL,
        [Source] nvarchar(80) NOT NULL,
        [IsApproved] bit NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceExchangeRates] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceExchangeRates_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceExchangeRates_Rate_Positive] CHECK ([RateToBase] > 0)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceFiscalPeriods] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(20) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [StartDate] date NOT NULL,
        [EndDate] date NOT NULL,
        [Status] int NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ClosedAtUtc] datetime2 NULL,
        [ClosedByUserId] nvarchar(450) NULL,
        CONSTRAINT [PK_FinanceFiscalPeriods] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceFiscalPeriods_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceFiscalPeriods_DateRange] CHECK ([EndDate] >= [StartDate])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceTaxCodes] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(24) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Kind] int NOT NULL,
        [RatePercent] decimal(9,6) NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [EffectiveTo] date NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_FinanceTaxCodes] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceTaxCodes_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceTaxCodes_Rate_Range] CHECK ([RatePercent] >= 0 AND [RatePercent] <= 100)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceBankAccounts] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [BankName] nvarchar(120) NOT NULL,
        [AccountTitle] nvarchar(160) NOT NULL,
        [AccountNumberMasked] nvarchar(64) NULL,
        [Iban] nvarchar(34) NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [GeneralLedgerAccountId] int NOT NULL,
        [IsActive] bit NOT NULL,
        CONSTRAINT [PK_FinanceBankAccounts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceBankAccounts_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceBankAccounts_FinanceAccounts_CompanyId_GeneralLedgerAccountId] FOREIGN KEY ([CompanyId], [GeneralLedgerAccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceFixedAssets] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [AssetCode] nvarchar(40) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Category] nvarchar(100) NULL,
        [AcquisitionDate] date NOT NULL,
        [AcquisitionCost] decimal(19,4) NOT NULL,
        [ResidualValue] decimal(19,4) NOT NULL,
        [UsefulLifeMonths] int NOT NULL,
        [DepreciationMethod] int NOT NULL,
        [AccumulatedDepreciation] decimal(19,4) NOT NULL,
        [AssetAccountId] int NOT NULL,
        [AccumulatedDepreciationAccountId] int NOT NULL,
        [DepreciationExpenseAccountId] int NOT NULL,
        [Status] int NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceFixedAssets] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceFixedAssets_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceFixedAssets_FinanceAccounts_CompanyId_AssetAccountId] FOREIGN KEY ([CompanyId], [AssetAccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceBudgets] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [Name] nvarchar(160) NOT NULL,
        [FiscalPeriodId] int NOT NULL,
        [Version] int NOT NULL,
        [IsApproved] bit NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceBudgets] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceBudgets_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceBudgets_FinanceFiscalPeriods_CompanyId_FiscalPeriodId] FOREIGN KEY ([CompanyId], [FiscalPeriodId]) REFERENCES [FinanceFiscalPeriods] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceJournals] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Number] nvarchar(40) NOT NULL,
        [JournalDate] date NOT NULL,
        [FiscalPeriodId] int NOT NULL,
        [Status] int NOT NULL,
        [Description] nvarchar(500) NOT NULL,
        [SourceModule] nvarchar(40) NOT NULL,
        [SourceDocumentType] nvarchar(80) NULL,
        [SourceDocumentId] nvarchar(80) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [SubmittedByUserId] nvarchar(450) NULL,
        [SubmittedAtUtc] datetime2 NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [PostedByUserId] nvarchar(450) NULL,
        [PostedAtUtc] datetime2 NULL,
        [ReversalOfJournalId] int NULL,
        [TotalDebit] decimal(19,4) NOT NULL,
        [TotalCredit] decimal(19,4) NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_FinanceJournals] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceJournals_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceJournals_FinanceFiscalPeriods_CompanyId_FiscalPeriodId] FOREIGN KEY ([CompanyId], [FiscalPeriodId]) REFERENCES [FinanceFiscalPeriods] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceBudgetLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [BudgetId] int NOT NULL,
        [AccountId] int NOT NULL,
        [CostCenterId] int NULL,
        [PeriodNumber] smallint NOT NULL,
        [BudgetAmount] decimal(19,4) NOT NULL,
        [ForecastAmount] decimal(19,4) NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        CONSTRAINT [PK_FinanceBudgetLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceBudgetLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceBudgetLines_FinanceAccounts_CompanyId_AccountId] FOREIGN KEY ([CompanyId], [AccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceBudgetLines_FinanceBudgets_CompanyId_BudgetId] FOREIGN KEY ([CompanyId], [BudgetId]) REFERENCES [FinanceBudgets] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_FinanceBudgetLines_FinanceCostCenters_CompanyId_CostCenterId] FOREIGN KEY ([CompanyId], [CostCenterId]) REFERENCES [FinanceCostCenters] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceJournalLines] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [JournalId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [AccountId] int NOT NULL,
        [Description] nvarchar(500) NULL,
        [Debit] decimal(19,4) NOT NULL,
        [Credit] decimal(19,4) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [ExchangeRate] decimal(19,8) NOT NULL,
        [ForeignDebit] decimal(19,4) NOT NULL,
        [ForeignCredit] decimal(19,4) NOT NULL,
        [CostCenterId] int NULL,
        [ProjectId] int NULL,
        [CounterpartyCode] nvarchar(80) NULL,
        [CounterpartyName] nvarchar(200) NULL,
        [DueDate] date NULL,
        CONSTRAINT [PK_FinanceJournalLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceJournalLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceJournalLines_OneSided] CHECK (([Debit] >= 0 AND [Credit] >= 0 AND NOT ([Debit] > 0 AND [Credit] > 0) AND ([Debit] > 0 OR [Credit] > 0))),
        CONSTRAINT [FK_FinanceJournalLines_FinanceAccounts_CompanyId_AccountId] FOREIGN KEY ([CompanyId], [AccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceJournalLines_FinanceCostCenters_CompanyId_CostCenterId] FOREIGN KEY ([CompanyId], [CostCenterId]) REFERENCES [FinanceCostCenters] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceJournalLines_FinanceJournals_CompanyId_JournalId] FOREIGN KEY ([CompanyId], [JournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinancePaymentDocuments] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [DocumentNumber] nvarchar(40) NOT NULL,
        [Method] int NOT NULL,
        [Status] int NOT NULL,
        [IsReceipt] bit NOT NULL,
        [Amount] decimal(19,4) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [DocumentDate] date NOT NULL,
        [DueDate] date NULL,
        [BankAccountId] int NULL,
        [InstrumentNumber] nvarchar(100) NULL,
        [CounterpartyName] nvarchar(160) NOT NULL,
        [CounterpartyCode] nvarchar(80) NULL,
        [Description] nvarchar(500) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [SettledAtUtc] datetime2 NULL,
        [JournalId] int NULL,
        CONSTRAINT [PK_FinancePaymentDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinancePaymentDocuments_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinancePaymentDocuments_Amount_Positive] CHECK ([Amount] > 0),
        CONSTRAINT [FK_FinancePaymentDocuments_FinanceBankAccounts_CompanyId_BankAccountId] FOREIGN KEY ([CompanyId], [BankAccountId]) REFERENCES [FinanceBankAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinancePaymentDocuments_FinanceJournals_CompanyId_JournalId] FOREIGN KEY ([CompanyId], [JournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceAccounts_CompanyId_Code] ON [FinanceAccounts] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceAccounts_CompanyId_ParentAccountId] ON [FinanceAccounts] ([CompanyId], [ParentAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceAuditEvents_CompanyId_EntityType_EntityId_OccurredAtUtc] ON [FinanceAuditEvents] ([CompanyId], [EntityType], [EntityId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceBankAccounts_CompanyId_Code] ON [FinanceBankAccounts] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBankAccounts_CompanyId_GeneralLedgerAccountId] ON [FinanceBankAccounts] ([CompanyId], [GeneralLedgerAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBudgetLines_CompanyId_AccountId] ON [FinanceBudgetLines] ([CompanyId], [AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceBudgetLines_CompanyId_BudgetId_AccountId_CostCenterId_PeriodNumber] ON [FinanceBudgetLines] ([CompanyId], [BudgetId], [AccountId], [CostCenterId], [PeriodNumber]) WHERE [CostCenterId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBudgetLines_CompanyId_CostCenterId] ON [FinanceBudgetLines] ([CompanyId], [CostCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceBudgets_CompanyId_Code_Version] ON [FinanceBudgets] ([CompanyId], [Code], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBudgets_CompanyId_FiscalPeriodId] ON [FinanceBudgets] ([CompanyId], [FiscalPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceCostCenters_CompanyId_Code] ON [FinanceCostCenters] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCostCenters_CompanyId_ParentCostCenterId] ON [FinanceCostCenters] ([CompanyId], [ParentCostCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceExchangeRates_CompanyId_CurrencyCode_EffectiveDate] ON [FinanceExchangeRates] ([CompanyId], [CurrencyCode], [EffectiveDate]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceFiscalPeriods_CompanyId_Code] ON [FinanceFiscalPeriods] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceFixedAssets_CompanyId_AssetAccountId] ON [FinanceFixedAssets] ([CompanyId], [AssetAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceFixedAssets_CompanyId_AssetCode] ON [FinanceFixedAssets] ([CompanyId], [AssetCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceJournalLines_CompanyId_AccountId] ON [FinanceJournalLines] ([CompanyId], [AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceJournalLines_CompanyId_CostCenterId] ON [FinanceJournalLines] ([CompanyId], [CostCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceJournalLines_CompanyId_JournalId_LineNumber] ON [FinanceJournalLines] ([CompanyId], [JournalId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceJournals_CompanyId_FiscalPeriodId_JournalDate_Status] ON [FinanceJournals] ([CompanyId], [FiscalPeriodId], [JournalDate], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceJournals_CompanyId_Number] ON [FinanceJournals] ([CompanyId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinancePaymentDocuments_CompanyId_BankAccountId] ON [FinancePaymentDocuments] ([CompanyId], [BankAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinancePaymentDocuments_CompanyId_DocumentNumber] ON [FinancePaymentDocuments] ([CompanyId], [DocumentNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinancePaymentDocuments_CompanyId_JournalId] ON [FinancePaymentDocuments] ([CompanyId], [JournalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceTaxCodes_CompanyId_Code_EffectiveFrom] ON [FinanceTaxCodes] ([CompanyId], [Code], [EffectiveFrom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213050614_FinanceGeneralLedgerFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213050614_FinanceGeneralLedgerFoundation', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213054700_FinanceJournalProjectAndReversalLinks'
)
BEGIN
    CREATE INDEX [IX_FinanceJournals_CompanyId_ReversalOfJournalId] ON [FinanceJournals] ([CompanyId], [ReversalOfJournalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213054700_FinanceJournalProjectAndReversalLinks'
)
BEGIN
    CREATE INDEX [IX_FinanceJournalLines_CompanyId_ProjectId] ON [FinanceJournalLines] ([CompanyId], [ProjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213054700_FinanceJournalProjectAndReversalLinks'
)
BEGIN
    ALTER TABLE [FinanceJournalLines] ADD CONSTRAINT [FK_FinanceJournalLines_Projects_CompanyId_ProjectId] FOREIGN KEY ([CompanyId], [ProjectId]) REFERENCES [Projects] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213054700_FinanceJournalProjectAndReversalLinks'
)
BEGIN
    ALTER TABLE [FinanceJournals] ADD CONSTRAINT [FK_FinanceJournals_FinanceJournals_CompanyId_ReversalOfJournalId] FOREIGN KEY ([CompanyId], [ReversalOfJournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213054700_FinanceJournalProjectAndReversalLinks'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213054700_FinanceJournalProjectAndReversalLinks', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213090510_AddFinanceTadbirSnapshotArchive'
)
BEGIN
    CREATE TABLE [FinanceTadbirImportBatches] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SourceSystem] nvarchar(40) NOT NULL,
        [SourceDatabase] nvarchar(128) NOT NULL,
        [SourceServer] nvarchar(128) NOT NULL,
        [SourceSnapshotAtUtc] datetime2 NOT NULL,
        [ImportedAtUtc] datetime2 NOT NULL,
        [ImportedByUserId] nvarchar(450) NOT NULL,
        [ImportedRowCount] int NOT NULL,
        [ImportedTableCount] int NOT NULL,
        [Sha256] nvarchar(64) NULL,
        [ControlSummaryJson] nvarchar(4000) NULL,
        [Status] nvarchar(40) NOT NULL,
        [IsReadOnlyArchive] bit NOT NULL,
        CONSTRAINT [PK_FinanceTadbirImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceTadbirImportBatches_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213090510_AddFinanceTadbirSnapshotArchive'
)
BEGIN
    CREATE TABLE [FinanceTadbirImportRows] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [BatchId] int NOT NULL,
        [SourceTable] nvarchar(128) NOT NULL,
        [SourceKey] nvarchar(160) NOT NULL,
        [ParentSourceKey] nvarchar(160) NULL,
        [SourceFiscalPeriodId] int NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [RowSha256] nvarchar(64) NOT NULL,
        CONSTRAINT [PK_FinanceTadbirImportRows] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FinanceTadbirImportRows_FinanceTadbirImportBatches_CompanyId_BatchId] FOREIGN KEY ([CompanyId], [BatchId]) REFERENCES [FinanceTadbirImportBatches] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213090510_AddFinanceTadbirSnapshotArchive'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirImportBatches_CompanyId_SourceSystem_SourceDatabase_ImportedAtUtc] ON [FinanceTadbirImportBatches] ([CompanyId], [SourceSystem], [SourceDatabase], [ImportedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213090510_AddFinanceTadbirSnapshotArchive'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_SourceFiscalPeriodId] ON [FinanceTadbirImportRows] ([CompanyId], [BatchId], [SourceTable], [SourceFiscalPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213090510_AddFinanceTadbirSnapshotArchive'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_SourceKey] ON [FinanceTadbirImportRows] ([CompanyId], [BatchId], [SourceTable], [SourceKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213090510_AddFinanceTadbirSnapshotArchive'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213090510_AddFinanceTadbirSnapshotArchive', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093611_AddFinanceTadbirParentLookupIndex'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_ParentSourceKey] ON [FinanceTadbirImportRows] ([CompanyId], [BatchId], [SourceTable], [ParentSourceKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213093611_AddFinanceTadbirParentLookupIndex'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213093611_AddFinanceTadbirParentLookupIndex', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213105101_FinanceRatioAccountClassification'
)
BEGIN
    CREATE TABLE [FinanceAccountAnalysisMappings] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [AccountId] int NOT NULL,
        [Role] int NOT NULL,
        [EffectiveFrom] date NOT NULL,
        [EffectiveTo] date NULL,
        [Note] nvarchar(500) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedByUserId] nvarchar(450) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_FinanceAccountAnalysisMappings] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceAccountAnalysisMappings_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceAccountAnalysisMappings_FinanceAccounts_CompanyId_AccountId] FOREIGN KEY ([CompanyId], [AccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213105101_FinanceRatioAccountClassification'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_EffectiveFrom] ON [FinanceAccountAnalysisMappings] ([CompanyId], [AccountId], [EffectiveFrom]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213105101_FinanceRatioAccountClassification'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213105101_FinanceRatioAccountClassification', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE TABLE [FinanceTadbirAccountMappings] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [FiscalPeriodId] int NOT NULL,
        [SourceFiscalPeriodId] int NOT NULL,
        [SourceAccountId] int NOT NULL,
        [SourceAccountCode] nvarchar(64) NOT NULL,
        [SourceAccountName] nvarchar(200) NOT NULL,
        [SourceParentAccountCode] nvarchar(64) NULL,
        [SourceLevel] smallint NOT NULL,
        [SourceCategory] smallint NOT NULL,
        [PortalAccountId] int NOT NULL,
        [RequiresReview] bit NOT NULL,
        [ReviewNote] nvarchar(1000) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedByUserId] nvarchar(450) NULL,
        [UpdatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_FinanceTadbirAccountMappings] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceTadbirAccountMappings_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceTadbirAccountMappings_FinanceAccounts_CompanyId_PortalAccountId] FOREIGN KEY ([CompanyId], [PortalAccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceTadbirAccountMappings_FinanceFiscalPeriods_CompanyId_FiscalPeriodId] FOREIGN KEY ([CompanyId], [FiscalPeriodId]) REFERENCES [FinanceFiscalPeriods] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE TABLE [FinanceTadbirJournalImports] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SourceFiscalPeriodId] int NOT NULL,
        [SourceTransactionId] int NOT NULL,
        [SourceSanadNo] int NOT NULL,
        [SourceDate] date NULL,
        [SourceLineCount] int NOT NULL,
        [ImportedLineCount] int NOT NULL,
        [OmittedLineCount] int NOT NULL,
        [SourceDebit] decimal(28,4) NOT NULL,
        [SourceCredit] decimal(28,4) NOT NULL,
        [Difference] decimal(28,4) NOT NULL,
        [Status] int NOT NULL,
        [JournalId] int NULL,
        [ReviewReason] nvarchar(1000) NULL,
        [SourcePayloadSha256] nvarchar(64) NOT NULL,
        [ImportedByUserId] nvarchar(450) NOT NULL,
        [ImportedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceTadbirJournalImports] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceTadbirJournalImports_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceTadbirJournalImports_FinanceJournals_CompanyId_JournalId] FOREIGN KEY ([CompanyId], [JournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE TABLE [FinanceTadbirJournalLineImports] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [JournalLineId] bigint NULL,
        [SourceFiscalPeriodId] int NOT NULL,
        [SourceArticleId] int NOT NULL,
        [SourceDetailAccountId] int NOT NULL,
        [SourceCostCenterCode] int NOT NULL,
        [SourceProjectCode] int NOT NULL,
        [SourceCurrencyId] int NOT NULL,
        [SourceCurrencyValue] decimal(28,6) NOT NULL,
        [OriginalDebit] decimal(28,6) NOT NULL,
        [OriginalCredit] decimal(28,6) NOT NULL,
        [NormalizationNote] nvarchar(200) NULL,
        [SourcePayloadSha256] nvarchar(64) NOT NULL,
        CONSTRAINT [PK_FinanceTadbirJournalLineImports] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceTadbirJournalLineImports_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceTadbirJournalLineImports_FinanceJournalLines_CompanyId_JournalLineId] FOREIGN KEY ([CompanyId], [JournalLineId]) REFERENCES [FinanceJournalLines] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirAccountMappings_CompanyId_FiscalPeriodId] ON [FinanceTadbirAccountMappings] ([CompanyId], [FiscalPeriodId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirAccountMappings_CompanyId_PortalAccountId] ON [FinanceTadbirAccountMappings] ([CompanyId], [PortalAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceTadbirAccountMappings_CompanyId_SourceFiscalPeriodId_SourceAccountCode] ON [FinanceTadbirAccountMappings] ([CompanyId], [SourceFiscalPeriodId], [SourceAccountCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirJournalImports_CompanyId_JournalId] ON [FinanceTadbirJournalImports] ([CompanyId], [JournalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceTadbirJournalImports_CompanyId_SourceFiscalPeriodId_SourceTransactionId] ON [FinanceTadbirJournalImports] ([CompanyId], [SourceFiscalPeriodId], [SourceTransactionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE INDEX [IX_FinanceTadbirJournalLineImports_CompanyId_JournalLineId] ON [FinanceTadbirJournalLineImports] ([CompanyId], [JournalLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceArticleId] ON [FinanceTadbirJournalLineImports] ([CompanyId], [SourceFiscalPeriodId], [SourceArticleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213112329_FinanceTadbirOperationalLedgerImport'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213112329_FinanceTadbirOperationalLedgerImport', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213230000_FinanceTadbirLineSourceTransactionKey'
)
BEGIN
    ALTER TABLE [FinanceTadbirJournalLineImports] ADD [SourceTransactionId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213230000_FinanceTadbirLineSourceTransactionKey'
)
BEGIN

    EXEC sys.sp_executesql N'
    UPDATE lineImport
    SET SourceTransactionId =
        CASE
            WHEN parsed.SourceTransactionId > 0 THEN parsed.SourceTransactionId
            ELSE -CONVERT(int, lineImport.Id)
        END,
        NormalizationNote =
        CASE
            WHEN parsed.SourceTransactionId > 0 THEN lineImport.NormalizationNote
            WHEN NULLIF(lineImport.NormalizationNote, '''') IS NULL THEN ''LEGACY_SOURCE_TRANSACTION_UNKNOWN''
            ELSE LEFT(lineImport.NormalizationNote + '';LEGACY_SOURCE_TRANSACTION_UNKNOWN'', 200)
        END
    FROM dbo.FinanceTadbirJournalLineImports AS lineImport
    LEFT JOIN dbo.FinanceJournalLines AS journalLine
        ON journalLine.CompanyId = lineImport.CompanyId
       AND journalLine.Id = lineImport.JournalLineId
    LEFT JOIN dbo.FinanceJournals AS journal
        ON journal.CompanyId = journalLine.CompanyId
       AND journal.Id = journalLine.JournalId
    CROSS APPLY
    (
        SELECT TRY_CONVERT(int,
            CASE
                WHEN CHARINDEX('':'', COALESCE(journal.SourceDocumentId, '''')) > 0
                THEN SUBSTRING(journal.SourceDocumentId, CHARINDEX('':'', journal.SourceDocumentId) + 1, 80)
                ELSE NULL
            END) AS SourceTransactionId
    ) AS parsed
    WHERE lineImport.SourceTransactionId IS NULL;

    ALTER TABLE dbo.FinanceTadbirJournalLineImports
        ALTER COLUMN SourceTransactionId int NOT NULL;

    DROP INDEX IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceArticleId
        ON dbo.FinanceTadbirJournalLineImports;

    CREATE UNIQUE INDEX IX_FinanceTadbirJournalLineImports_CompanyId_SourceFiscalPeriodId_SourceTransactionId_SourceArticleId
        ON dbo.FinanceTadbirJournalLineImports(CompanyId, SourceFiscalPeriodId, SourceTransactionId, SourceArticleId);
    ';

END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261213230000_FinanceTadbirLineSourceTransactionKey'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261213230000_FinanceTadbirLineSourceTransactionKey', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214120000_FinanceAccountAnalysisMappingMultiRole'
)
BEGIN
    DROP INDEX [IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_EffectiveFrom] ON [FinanceAccountAnalysisMappings];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214120000_FinanceAccountAnalysisMappingMultiRole'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_Role_EffectiveFrom] ON [FinanceAccountAnalysisMappings] ([CompanyId], [AccountId], [Role], [EffectiveFrom]) WHERE [CompanyId] IS NOT NULL AND [AccountId] IS NOT NULL AND [Role] IS NOT NULL AND [EffectiveFrom] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214120000_FinanceAccountAnalysisMappingMultiRole'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214120000_FinanceAccountAnalysisMappingMultiRole', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140000_ArchiveActivityLogs'
)
BEGIN
    CREATE INDEX [IX_ActivityLogs_CompanyId_OccurredAt] ON [ActivityLogs] ([CompanyId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140000_ArchiveActivityLogs'
)
BEGIN
    CREATE TABLE [ActivityLogArchives] (
        [Id] bigint NOT NULL IDENTITY,
        [OriginalActivityLogId] bigint NOT NULL,
        [CompanyId] int NOT NULL,
        [UserId] nvarchar(max) NOT NULL,
        [ActionKey] nvarchar(max) NOT NULL,
        [PreviousValue] nvarchar(max) NULL,
        [NewValue] nvarchar(max) NULL,
        [Description] nvarchar(max) NOT NULL,
        [EntityType] nvarchar(max) NULL,
        [EntityId] nvarchar(max) NULL,
        [OccurredAt] datetime2 NOT NULL,
        [ArchivedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ActivityLogArchives] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140000_ArchiveActivityLogs'
)
BEGIN
    CREATE INDEX [IX_ActivityLogArchives_CompanyId_OccurredAt] ON [ActivityLogArchives] ([CompanyId], [OccurredAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140000_ArchiveActivityLogs'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ActivityLogArchives_OriginalActivityLogId] ON [ActivityLogArchives] ([OriginalActivityLogId]) WHERE [OriginalActivityLogId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261214140000_ArchiveActivityLogs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261214140000_ArchiveActivityLogs', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    ALTER TABLE [SupplierPayments] ADD [BankAccountId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    ALTER TABLE [SupplierPayments] ADD [FinanceJournalId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    ALTER TABLE [SupplierInvoices] ADD [FinanceJournalId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SupplierInvoices_CompanyId_FinanceJournalId] ON [SupplierInvoices] ([CompanyId], [FinanceJournalId]) WHERE [FinanceJournalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    CREATE INDEX [IX_SupplierPayments_CompanyId_BankAccountId] ON [SupplierPayments] ([CompanyId], [BankAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SupplierPayments_CompanyId_FinanceJournalId] ON [SupplierPayments] ([CompanyId], [FinanceJournalId]) WHERE [FinanceJournalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    ALTER TABLE [SupplierInvoices] ADD CONSTRAINT [FK_SupplierInvoices_FinanceJournals_CompanyId_FinanceJournalId] FOREIGN KEY ([CompanyId], [FinanceJournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    ALTER TABLE [SupplierPayments] ADD CONSTRAINT [FK_SupplierPayments_FinanceBankAccounts_CompanyId_BankAccountId] FOREIGN KEY ([CompanyId], [BankAccountId]) REFERENCES [FinanceBankAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    ALTER TABLE [SupplierPayments] ADD CONSTRAINT [FK_SupplierPayments_FinanceJournals_CompanyId_FinanceJournalId] FOREIGN KEY ([CompanyId], [FinanceJournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215062253_LinkSupplierPaymentsToGeneralLedger'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215062253_LinkSupplierPaymentsToGeneralLedger', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD [AcquisitionDocumentNumber] nvarchar(80) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD [AssetTag] nvarchar(40) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD [CostCenterId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD [LocationCode] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD [SerialNumber] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD [SupplierName] nvarchar(160) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceFixedAssets_CompanyId_AssetTag] ON [FinanceFixedAssets] ([CompanyId], [AssetTag]) WHERE [AssetTag] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    CREATE INDEX [IX_FinanceFixedAssets_CompanyId_CostCenterId] ON [FinanceFixedAssets] ([CompanyId], [CostCenterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    ALTER TABLE [FinanceFixedAssets] ADD CONSTRAINT [FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_CostCenterId] FOREIGN KEY ([CompanyId], [CostCenterId]) REFERENCES [FinanceCostCenters] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261215101616_AddFinanceFixedAssetTraceability'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261215101616_AddFinanceFixedAssetTraceability', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216055105_AddKnowledgeBaseArticles'
)
BEGIN
    CREATE TABLE [KnowledgeArticles] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [Category] nvarchar(80) NOT NULL,
        [Summary] nvarchar(1000) NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [Tags] nvarchar(500) NOT NULL,
        [IsPublished] bit NOT NULL,
        [IsPinned] bit NOT NULL,
        [CreatedByUserId] nvarchar(450) NULL,
        [UpdatedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [PublishedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_KnowledgeArticles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216055105_AddKnowledgeBaseArticles'
)
BEGIN
    CREATE INDEX [IX_KnowledgeArticles_CompanyId_IsPinned_UpdatedAtUtc] ON [KnowledgeArticles] ([CompanyId], [IsPinned], [UpdatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216055105_AddKnowledgeBaseArticles'
)
BEGIN
    CREATE INDEX [IX_KnowledgeArticles_CompanyId_IsPublished_Category] ON [KnowledgeArticles] ([CompanyId], [IsPublished], [Category]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216055105_AddKnowledgeBaseArticles'
)
BEGIN
    INSERT INTO dbo.KnowledgeArticles
        (CompanyId, Title, Category, Summary, Content, Tags, IsPublished, IsPinned, CreatedAtUtc, UpdatedAtUtc, PublishedAtUtc)
    SELECT c.Id, v.Title, v.Category, v.Summary, v.Content, v.Tags, 1, v.IsPinned, SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME()
    FROM dbo.Companies AS c
    CROSS JOIN (VALUES
        (N'Ø«Ø¨Øª Ùˆ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ Ø¯Ø±Ø®ÙˆØ§Ø³Øªâ€ŒÙ‡Ø§ÛŒ Ø³Ø§Ø²Ù…Ø§Ù†ÛŒ', N'ÙØ±Ø¢ÛŒÙ†Ø¯Ù‡Ø§', N'Ø±ÙˆØ´ Ø«Ø¨Øª Ø¯Ø±Ø®ÙˆØ§Ø³ØªØŒ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ ÙˆØ¶Ø¹ÛŒØª Ùˆ ØªÚ©Ù…ÛŒÙ„ Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ù…ÙˆØ±Ø¯Ù†ÛŒØ§Ø².', N'Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø±Ø§ Ø§Ø² ÙØ±Ù… Ù…Ø±ØªØ¨Ø· Ø«Ø¨Øª Ú©Ù†ÛŒØ¯ØŒ Ø´Ø±Ø­ Ø±ÙˆØ´Ù† Ùˆ Ù…Ø³ØªÙ†Ø¯Ø§Øª Ù„Ø§Ø²Ù… Ø±Ø§ Ø§Ø¶Ø§ÙÙ‡ Ú©Ù†ÛŒØ¯ØŒ Ú©Ø¯ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ Ø±Ø§ Ù†Ú¯Ù‡ Ø¯Ø§Ø±ÛŒØ¯ Ùˆ ÙˆØ¶Ø¹ÛŒØª Ø±Ø§ Ø§Ø² Ø¨Ø®Ø´ Ø¯Ø±Ø®ÙˆØ§Ø³Øªâ€ŒÙ‡Ø§ÛŒ Ù…Ù† Ø¯Ù†Ø¨Ø§Ù„ Ú©Ù†ÛŒØ¯. Ø¨Ø±Ø§ÛŒ Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ Ø§Ø² ÙØ±Ù… Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ Ø§Ø³ØªÙØ§Ø¯Ù‡ Ú©Ù†ÛŒØ¯Ø› Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø¯Ù…Øª ÙÙ†Ø§ÙˆØ±ÛŒ Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø§Ø² Ù…ÛŒØ² Ø®Ø¯Ù…Ø§Øª Ø«Ø¨Øª Ù…ÛŒâ€ŒØ´ÙˆØ¯.', N'Ø¯Ø±Ø®ÙˆØ§Ø³ØªØŒ Ú¯Ø±Ø¯Ø´ Ú©Ø§Ø±ØŒ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ', 1),
        (N'Ú¯Ø±Ø¯Ø´ Ú©Ø§Ø± Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ ØªØ§ Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯', N'ØªØ¯Ø§Ø±Ú©Ø§Øª Ùˆ Ø®Ø±ÛŒØ¯', N'Ù…Ø±ÙˆØ± Ù…Ø±Ø§Ø­Ù„ Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ØŒ Ø§Ø³ØªØ¹Ù„Ø§Ù… Ø¨Ù‡Ø§ØŒ ØªØ£ÛŒÛŒØ¯ Ùˆ Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯.', N'Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ Ø¨Ø§ÛŒØ¯ Ø´Ø§Ù…Ù„ Ø´Ø±Ø­ Ú©Ø§Ù„Ø§ ÛŒØ§ Ø®Ø¯Ù…ØªØŒ Ù…Ù‚Ø¯Ø§Ø±ØŒ ÙˆØ§Ø­Ø¯ØŒ Ø²Ù…Ø§Ù† Ù…ÙˆØ±Ø¯Ù†ÛŒØ§Ø²ØŒ Ù…Ø±Ú©Ø² Ù‡Ø²ÛŒÙ†Ù‡ Ùˆ Ù…Ø´Ø®ØµØ§Øª ÙÙ†ÛŒ Ø¨Ø§Ø´Ø¯. Ù¾Ø³ Ø§Ø² Ø¨Ø±Ø±Ø³ÛŒ Ùˆ ØªØ£ÛŒÛŒØ¯ØŒ Ø§Ø³ØªØ¹Ù„Ø§Ù… Ø¨Ù‡Ø§ Ùˆ Ù…Ù‚Ø§ÛŒØ³Ù‡ Ù¾ÛŒØ´Ù†Ù‡Ø§Ø¯Ù‡Ø§ Ø§Ù†Ø¬Ø§Ù… Ù…ÛŒâ€ŒØ´ÙˆØ¯. Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯ ØªÙ†Ù‡Ø§ Ù¾Ø³ Ø§Ø² Ø·ÛŒ Ø³Ø·Ø­ ØªØ£ÛŒÛŒØ¯ Ù…Ø¬Ø§Ø² ØµØ§Ø¯Ø± Ù…ÛŒâ€ŒØ´ÙˆØ¯ Ùˆ Ø±Ø³ÛŒØ¯ Ú©Ø§Ù„Ø§ Ùˆ ÙØ§Ú©ØªÙˆØ± ØªØ£Ù…ÛŒÙ†â€ŒÚ©Ù†Ù†Ø¯Ù‡ Ø¨Ø§ÛŒØ¯ Ø¨Ù‡ Ù‡Ù…Ø§Ù† Ø³ÙØ§Ø±Ø´ Ù…Ø±ØªØ¨Ø· Ø´ÙˆÙ†Ø¯.', N'Ø®Ø±ÛŒØ¯ØŒ Ø§Ø³ØªØ¹Ù„Ø§Ù… Ø¨Ù‡Ø§ØŒ Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯ØŒ ØªØ£Ù…ÛŒÙ†â€ŒÚ©Ù†Ù†Ø¯Ù‡', 0),
        (N'Ø§ØµÙˆÙ„ Ø§Ù…Ù†ÛŒØª Ø­Ø³Ø§Ø¨ Ú©Ø§Ø±Ø¨Ø±ÛŒ Ùˆ Ø§Ø·Ù„Ø§Ø¹Ø§Øª', N'Ø§Ù…Ù†ÛŒØª Ø§Ø·Ù„Ø§Ø¹Ø§Øª', N'Ù‚ÙˆØ§Ø¹Ø¯ Ù¾Ø§ÛŒÙ‡ Ø¨Ø±Ø§ÛŒ Ø­ÙØ§Ø¸Øª Ø§Ø² Ø­Ø³Ø§Ø¨ØŒ Ø±Ù…Ø² Ø¹Ø¨ÙˆØ± Ùˆ Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø³Ø§Ø²Ù…Ø§Ù†.', N'Ø±Ù…Ø² Ø¹Ø¨ÙˆØ± Ø±Ø§ Ø¨Ø§ Ø¯ÛŒÚ¯Ø±Ø§Ù† Ø¨Ù‡ Ø§Ø´ØªØ±Ø§Ú© Ù†Ú¯Ø°Ø§Ø±ÛŒØ¯ØŒ Ø§Ø² Ø±Ù…Ø²Ù‡Ø§ÛŒ ØªÚ©Ø±Ø§Ø±ÛŒ Ø§Ø³ØªÙØ§Ø¯Ù‡ Ù†Ú©Ù†ÛŒØ¯ØŒ Ù‡Ù†Ú¯Ø§Ù… ØªØ±Ú© Ù…ÛŒØ² Ø§Ø² Ø³Ø§Ù…Ø§Ù†Ù‡ Ø®Ø§Ø±Ø¬ Ø´ÙˆÛŒØ¯ Ùˆ Ù‡Ø± Ø±Ø®Ø¯Ø§Ø¯ Ù…Ø´Ú©ÙˆÚ© Ø±Ø§ Ø¨Ù‡ Ù…Ø¯ÛŒØ± Ø³Ø§Ù…Ø§Ù†Ù‡ Ú¯Ø²Ø§Ø±Ø´ Ú©Ù†ÛŒØ¯. Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ù…Ø­Ø±Ù…Ø§Ù†Ù‡ Ø±Ø§ Ø¯Ø± Ø¯Ø±Ø®ÙˆØ§Ø³Øªâ€ŒÙ‡Ø§ ÛŒØ§ Ù¾ÛŒØ§Ù…â€ŒÙ‡Ø§ÛŒÛŒ Ú©Ù‡ Ù…Ø®Ø§Ø·Ø¨ Ù…Ø¬Ø§Ø² Ù†Ø¯Ø§Ø±Ù†Ø¯ Ø¯Ø±Ø¬ Ù†Ú©Ù†ÛŒØ¯. Ø¯Ø³ØªØ±Ø³ÛŒâ€ŒÙ‡Ø§ Ø¨Ø§ÛŒØ¯ Ø¨Ø± Ø§Ø³Ø§Ø³ Ù†Ù‚Ø´ Ùˆ Ù…Ø³Ø¦ÙˆÙ„ÛŒØª Ø´ØºÙ„ÛŒ ØªØ®ØµÛŒØµ ÛŒØ§Ø¨Ù†Ø¯.', N'Ø§Ù…Ù†ÛŒØªØŒ Ø±Ù…Ø² Ø¹Ø¨ÙˆØ±ØŒ Ø¯Ø³ØªØ±Ø³ÛŒØŒ Ù…Ø­Ø±Ù…Ø§Ù†Ú¯ÛŒ', 0),
        (N'Ø«Ø¨Øª Ùˆ Ú©Ù†ØªØ±Ù„ Ù…Ø³ØªÙ†Ø¯Ø§Øª Ù…Ø§Ù„ÛŒ Ùˆ Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒ', N'Ù…Ø§Ù„ÛŒ Ùˆ Ø­Ø³Ø§Ø¨Ø¯Ø§Ø±ÛŒ', N'Ù†Ú©Ø§Øª Ù„Ø§Ø²Ù… Ø¨Ø±Ø§ÛŒ Ø«Ø¨Øª Ø³Ù†Ø¯ Ùˆ ØªØ·Ø¨ÛŒÙ‚ Ú¯Ø²Ø§Ø±Ø´â€ŒÙ‡Ø§ÛŒ Ù…Ø§Ù„ÛŒ Ø¨Ø§ Ù…Ø³ØªÙ†Ø¯Ø§Øª Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒ.', N'Ù‡Ø± Ø«Ø¨Øª Ù…Ø§Ù„ÛŒ Ø¨Ø§ÛŒØ¯ Ø¯Ø§Ø±Ø§ÛŒ ØªØ§Ø±ÛŒØ® Ø¯ÙˆØ±Ù‡ Ù…Ø§Ù„ÛŒØŒ Ø´Ø±Ø­ Ø±ÙˆØ´Ù†ØŒ Ø­Ø³Ø§Ø¨â€ŒÙ‡Ø§ÛŒ ØµØ­ÛŒØ­ØŒ Ù…Ø±Ú©Ø² Ù‡Ø²ÛŒÙ†Ù‡ Ø¯Ø± ØµÙˆØ±Øª Ù„Ø²ÙˆÙ… Ùˆ Ù¾ÛŒÙˆØ³Øª Ù‚Ø§Ø¨Ù„ Ø±Ø¯ÛŒØ§Ø¨ÛŒ Ø¨Ø§Ø´Ø¯. Ù¾ÛŒØ´ Ø§Ø² Ù†Ù‡Ø§ÛŒÛŒâ€ŒØ³Ø§Ø²ÛŒØŒ ØªÙˆØ§Ø²Ù† Ø¨Ø¯Ù‡Ú©Ø§Ø± Ùˆ Ø¨Ø³ØªØ§Ù†Ú©Ø§Ø± Ùˆ Ø§Ø±ØªØ¨Ø§Ø· Ø³Ù†Ø¯ Ø¨Ø§ Ù…Ø¯Ø±Ú© Ø§ØµÙ„ÛŒ Ø¨Ø±Ø±Ø³ÛŒ Ø´ÙˆØ¯. Ø§Ø±Ù‚Ø§Ù… Ú¯Ø²Ø§Ø±Ø´â€ŒÙ‡Ø§ÛŒ ØªØ­Ù„ÛŒÙ„ÛŒ Ø¨Ø§ÛŒØ¯ Ø¨Ø§ ØµÙˆØ±Øªâ€ŒÙ‡Ø§ÛŒ Ù…Ø§Ù„ÛŒ Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒâ€ŒØ´Ø¯Ù‡ Ùˆ ÛŒØ§Ø¯Ø¯Ø§Ø´Øªâ€ŒÙ‡Ø§ÛŒ ØªÙˆØ¶ÛŒØ­ÛŒ ØªØ·Ø¨ÛŒÙ‚ Ø¯Ø§Ø¯Ù‡ Ø´ÙˆÙ†Ø¯Ø› Ø§Ø®ØªÙ„Ø§Ùâ€ŒÙ‡Ø§ Ø¨Ø§ÛŒØ¯ Ù…Ø³ØªÙ†Ø¯ Ùˆ Ø¨Ø±Ø±Ø³ÛŒ Ø´ÙˆÙ†Ø¯ Ùˆ Ù†Ø¨Ø§ÛŒØ¯ Ø¨Ø§ ØªØºÛŒÛŒØ± ØµÙˆØ±ÛŒ Ù…Ø§Ù†Ø¯Ù‡â€ŒÙ‡Ø§ Ù¾Ù†Ù‡Ø§Ù† Ø´ÙˆÙ†Ø¯.', N'Ù…Ø§Ù„ÛŒØŒ Ø³Ù†Ø¯ Ø­Ø³Ø§Ø¨Ø¯Ø§Ø±ÛŒØŒ Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒØŒ ØªØ·Ø¨ÛŒÙ‚', 0)
    ) AS v(Title, Category, Summary, Content, Tags, IsPinned)
    WHERE NOT EXISTS (SELECT 1 FROM dbo.KnowledgeArticles AS a WHERE a.CompanyId = c.Id AND a.Title = v.Title);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216055105_AddKnowledgeBaseArticles'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216055105_AddKnowledgeBaseArticles', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216064217_AddPersonalDirectoryContacts'
)
BEGIN
    CREATE TABLE [PersonalDirectoryContacts] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [FullName] nvarchar(160) NOT NULL,
        [Organization] nvarchar(160) NULL,
        [Department] nvarchar(120) NULL,
        [Position] nvarchar(120) NULL,
        [WorkPhone] nvarchar(40) NULL,
        [MobilePhone] nvarchar(40) NULL,
        [Email] nvarchar(254) NULL,
        [Notes] nvarchar(2000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_PersonalDirectoryContacts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216064217_AddPersonalDirectoryContacts'
)
BEGIN
    CREATE INDEX [IX_PersonalDirectoryContacts_CompanyId_OwnerUserId_FullName] ON [PersonalDirectoryContacts] ([CompanyId], [OwnerUserId], [FullName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261216064217_AddPersonalDirectoryContacts'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261216064217_AddPersonalDirectoryContacts', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    CREATE TABLE [ControlledDocuments] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [DocumentCode] nvarchar(40) NOT NULL,
        [Title] nvarchar(200) NOT NULL,
        [DocumentType] nvarchar(24) NOT NULL,
        [Version] nvarchar(40) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [OriginalFileName] nvarchar(260) NOT NULL,
        [StoredFileName] nvarchar(180) NOT NULL,
        [ContentType] nvarchar(120) NOT NULL,
        [Sha256] nvarchar(64) NOT NULL,
        [FileSize] bigint NOT NULL,
        [UploadedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [UploadedAtUtc] datetime2 NOT NULL,
        [ApprovedAtUtc] datetime2 NULL,
        [EffectiveAtUtc] datetime2 NULL,
        [SupersededAtUtc] datetime2 NULL,
        [IsCurrent] bit NOT NULL,
        CONSTRAINT [PK_ControlledDocuments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    CREATE TABLE [DocumentChangeRequests] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ControlledDocumentId] int NOT NULL,
        [ChangeReason] nvarchar(2000) NOT NULL,
        [Status] nvarchar(32) NOT NULL,
        [RequestedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [AssignedControllerUserId] nvarchar(450) NULL,
        [DecisionNote] nvarchar(2000) NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [DecidedAtUtc] datetime2 NULL,
        [AppliedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_DocumentChangeRequests] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ControlledDocuments_CompanyId_DocumentCode_Version] ON [ControlledDocuments] ([CompanyId], [DocumentCode], [Version]) WHERE [CompanyId] IS NOT NULL AND [DocumentCode] IS NOT NULL AND [Version] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    CREATE INDEX [IX_ControlledDocuments_CompanyId_IsCurrent_Status] ON [ControlledDocuments] ([CompanyId], [IsCurrent], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    CREATE INDEX [IX_DocumentChangeRequests_CompanyId_AssignedControllerUserId_Status] ON [DocumentChangeRequests] ([CompanyId], [AssignedControllerUserId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    CREATE INDEX [IX_DocumentChangeRequests_CompanyId_Status_RequestedAtUtc] ON [DocumentChangeRequests] ([CompanyId], [Status], [RequestedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217065508_AddControlledDocumentEqms'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217065508_AddControlledDocumentEqms', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE TABLE [SalesOrders] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [OrderNumber] nvarchar(40) NOT NULL,
        [CustomerId] int NOT NULL,
        [QuotationId] int NULL,
        [Source] int NOT NULL,
        [Status] int NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [OrderDateUtc] datetime2 NOT NULL,
        [RequestedDeliveryDateUtc] datetime2 NULL,
        [PaymentTerms] nvarchar(500) NOT NULL,
        [DeliveryTerms] nvarchar(500) NOT NULL,
        [Notes] nvarchar(4000) NOT NULL,
        [OwnerUserId] nvarchar(450) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [Subtotal] decimal(18,2) NOT NULL,
        [DiscountTotal] decimal(18,2) NOT NULL,
        [TaxTotal] decimal(18,2) NOT NULL,
        [GrandTotal] decimal(18,2) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SalesOrders] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SalesOrders_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_SalesOrders_CrmCustomers_CompanyId_CustomerId] FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalesOrders_CrmQuotations_CompanyId_QuotationId] FOREIGN KEY ([CompanyId], [QuotationId]) REFERENCES [CrmQuotations] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE TABLE [SalesOrderLines] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SalesOrderId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [InventoryItemId] int NULL,
        [ProductCode] nvarchar(64) NOT NULL,
        [ProductNameSnapshot] nvarchar(200) NOT NULL,
        [Unit] nvarchar(40) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [Quantity] decimal(18,4) NOT NULL,
        [UnitPrice] decimal(18,4) NOT NULL,
        [DiscountAmount] decimal(18,2) NOT NULL,
        [TaxAmount] decimal(18,2) NOT NULL,
        [LineTotal] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_SalesOrderLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SalesOrderLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_SalesOrderLines_SalesOrders_CompanyId_SalesOrderId] FOREIGN KEY ([CompanyId], [SalesOrderId]) REFERENCES [SalesOrders] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_SalesOrderLines_InventoryItems_CompanyId_InventoryItemId] FOREIGN KEY ([CompanyId], [InventoryItemId]) REFERENCES [InventoryItems] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE TABLE [SalesOrderEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SalesOrderId] int NOT NULL,
        [ActorUserId] nvarchar(450) NOT NULL,
        [ActionKey] nvarchar(80) NOT NULL,
        [PreviousStatus] int NULL,
        [NewStatus] int NULL,
        [Comment] nvarchar(1000) NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_SalesOrderEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SalesOrderEvents_SalesOrders_CompanyId_SalesOrderId] FOREIGN KEY ([CompanyId], [SalesOrderId]) REFERENCES [SalesOrders] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesOrders_CompanyId_OrderNumber] ON [SalesOrders] ([CompanyId], [OrderNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE INDEX [IX_SalesOrders_CompanyId_Status_OrderDateUtc] ON [SalesOrders] ([CompanyId], [Status], [OrderDateUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE INDEX [IX_SalesOrders_CompanyId_CustomerId] ON [SalesOrders] ([CompanyId], [CustomerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE INDEX [IX_SalesOrders_CompanyId_QuotationId] ON [SalesOrders] ([CompanyId], [QuotationId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SalesOrderLines_CompanyId_SalesOrderId_LineNumber] ON [SalesOrderLines] ([CompanyId], [SalesOrderId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE INDEX [IX_SalesOrderLines_CompanyId_InventoryItemId] ON [SalesOrderLines] ([CompanyId], [InventoryItemId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    CREATE INDEX [IX_SalesOrderEvents_CompanyId_SalesOrderId_OccurredAtUtc] ON [SalesOrderEvents] ([CompanyId], [SalesOrderId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261217170000_AddNativeSalesOrders'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261217170000_AddNativeSalesOrders', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceBankStatements] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [BankAccountId] int NOT NULL,
        [StatementNumber] nvarchar(48) NOT NULL,
        [PeriodStart] date NOT NULL,
        [PeriodEnd] date NOT NULL,
        [OpeningBalance] decimal(19,4) NOT NULL,
        [ClosingBalance] decimal(19,4) NOT NULL,
        [Status] int NOT NULL,
        [SourceFileName] nvarchar(260) NULL,
        [ImportedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceBankStatements] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceBankStatements_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceBankStatements_DateRange] CHECK ([PeriodEnd] >= [PeriodStart]),
        CONSTRAINT [FK_FinanceBankStatements_FinanceBankAccounts_CompanyId_BankAccountId] FOREIGN KEY ([CompanyId], [BankAccountId]) REFERENCES [FinanceBankAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceCashboxes] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(32) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [GeneralLedgerAccountId] int NOT NULL,
        [CustodianUserId] nvarchar(450) NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceCashboxes] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceCashboxes_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceCashboxes_FinanceAccounts_CompanyId_GeneralLedgerAccountId] FOREIGN KEY ([CompanyId], [GeneralLedgerAccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceCheckBooks] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [BankAccountId] int NOT NULL,
        [BookNumber] nvarchar(40) NOT NULL,
        [Series] nvarchar(32) NULL,
        [StartNumber] nvarchar(40) NOT NULL,
        [EndNumber] nvarchar(40) NOT NULL,
        [NextNumber] nvarchar(40) NULL,
        [Status] int NOT NULL,
        [IssuedDate] date NULL,
        [BranchName] nvarchar(120) NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceCheckBooks] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceCheckBooks_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceCheckBooks_FinanceBankAccounts_CompanyId_BankAccountId] FOREIGN KEY ([CompanyId], [BankAccountId]) REFERENCES [FinanceBankAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceBankReconciliations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [StatementId] int NOT NULL,
        [ReconciliationNumber] nvarchar(40) NOT NULL,
        [Status] int NOT NULL,
        [StatementClosingBalance] decimal(19,4) NOT NULL,
        [BookBalance] decimal(19,4) NOT NULL,
        [Difference] decimal(19,4) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CompletedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_FinanceBankReconciliations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceBankReconciliations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceBankReconciliations_FinanceBankStatements_CompanyId_StatementId] FOREIGN KEY ([CompanyId], [StatementId]) REFERENCES [FinanceBankStatements] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceBankStatementLines] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [StatementId] int NOT NULL,
        [LineNumber] int NOT NULL,
        [TransactionDate] date NOT NULL,
        [ValueDate] date NULL,
        [ExternalReference] nvarchar(100) NULL,
        [Description] nvarchar(500) NULL,
        [Debit] decimal(19,4) NOT NULL,
        [Credit] decimal(19,4) NOT NULL,
        [RunningBalance] decimal(19,4) NULL,
        [Status] int NOT NULL,
        [JournalId] int NULL,
        [JournalLineId] bigint NULL,
        [PaymentDocumentId] int NULL,
        [MatchedByUserId] nvarchar(450) NULL,
        [MatchedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_FinanceBankStatementLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceBankStatementLines_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceBankStatementLines_OneSided] CHECK (([Debit] >= 0 AND [Credit] >= 0 AND NOT ([Debit] > 0 AND [Credit] > 0) AND ([Debit] > 0 OR [Credit] > 0))),
        CONSTRAINT [FK_FinanceBankStatementLines_FinanceBankStatements_CompanyId_StatementId] FOREIGN KEY ([CompanyId], [StatementId]) REFERENCES [FinanceBankStatements] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_FinanceBankStatementLines_FinanceJournalLines_CompanyId_JournalLineId] FOREIGN KEY ([CompanyId], [JournalLineId]) REFERENCES [FinanceJournalLines] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceBankStatementLines_FinanceJournals_CompanyId_JournalId] FOREIGN KEY ([CompanyId], [JournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceBankStatementLines_FinancePaymentDocuments_CompanyId_PaymentDocumentId] FOREIGN KEY ([CompanyId], [PaymentDocumentId]) REFERENCES [FinancePaymentDocuments] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceCashTransactions] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CashboxId] int NOT NULL,
        [CounterCashboxId] int NULL,
        [Number] nvarchar(40) NOT NULL,
        [Type] int NOT NULL,
        [Status] int NOT NULL,
        [Amount] decimal(19,4) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TransactionDate] date NOT NULL,
        [CounterpartyName] nvarchar(160) NULL,
        [Description] nvarchar(500) NULL,
        [JournalId] int NULL,
        [JournalLineId] bigint NULL,
        [PaymentDocumentId] int NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [ApprovedByUserId] nvarchar(450) NULL,
        [PostedByUserId] nvarchar(450) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [PostedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_FinanceCashTransactions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceCashTransactions_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceCashTransactions_Amount_Positive] CHECK ([Amount] > 0),
        CONSTRAINT [FK_FinanceCashTransactions_FinanceCashboxes_CompanyId_CashboxId] FOREIGN KEY ([CompanyId], [CashboxId]) REFERENCES [FinanceCashboxes] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceCashTransactions_FinanceCashboxes_CompanyId_CounterCashboxId] FOREIGN KEY ([CompanyId], [CounterCashboxId]) REFERENCES [FinanceCashboxes] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceCashTransactions_FinanceJournalLines_CompanyId_JournalLineId] FOREIGN KEY ([CompanyId], [JournalLineId]) REFERENCES [FinanceJournalLines] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceCashTransactions_FinanceJournals_CompanyId_JournalId] FOREIGN KEY ([CompanyId], [JournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceCashTransactions_FinancePaymentDocuments_CompanyId_PaymentDocumentId] FOREIGN KEY ([CompanyId], [PaymentDocumentId]) REFERENCES [FinancePaymentDocuments] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceChecks] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Type] int NOT NULL,
        [Status] int NOT NULL,
        [CheckBookId] int NULL,
        [BankAccountId] int NULL,
        [PaymentDocumentId] int NULL,
        [CheckNumber] nvarchar(40) NOT NULL,
        [Series] nvarchar(32) NULL,
        [SerialNumber] nvarchar(64) NULL,
        [SayadNumber] nvarchar(64) NULL,
        [Amount] decimal(19,4) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [IssueDate] date NULL,
        [DueDate] date NOT NULL,
        [DrawerOrPayee] nvarchar(160) NULL,
        [BankName] nvarchar(120) NULL,
        [BranchName] nvarchar(120) NULL,
        [BranchCode] nvarchar(40) NULL,
        [Description] nvarchar(500) NULL,
        [JournalId] int NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceChecks] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceChecks_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceChecks_Amount_Positive] CHECK ([Amount] > 0),
        CONSTRAINT [FK_FinanceChecks_FinanceBankAccounts_CompanyId_BankAccountId] FOREIGN KEY ([CompanyId], [BankAccountId]) REFERENCES [FinanceBankAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceChecks_FinanceCheckBooks_CompanyId_CheckBookId] FOREIGN KEY ([CompanyId], [CheckBookId]) REFERENCES [FinanceCheckBooks] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceChecks_FinanceJournals_CompanyId_JournalId] FOREIGN KEY ([CompanyId], [JournalId]) REFERENCES [FinanceJournals] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceChecks_FinancePaymentDocuments_CompanyId_PaymentDocumentId] FOREIGN KEY ([CompanyId], [PaymentDocumentId]) REFERENCES [FinancePaymentDocuments] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE TABLE [FinanceCheckStatusHistories] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CheckId] int NOT NULL,
        [PreviousStatus] int NULL,
        [NewStatus] int NOT NULL,
        [EffectiveDate] date NOT NULL,
        [ReferenceNumber] nvarchar(100) NULL,
        [Reason] nvarchar(500) NULL,
        [ChangedByUserId] nvarchar(450) NOT NULL,
        [ChangedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceCheckStatusHistories] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceCheckStatusHistories_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceCheckStatusHistories_FinanceChecks_CompanyId_CheckId] FOREIGN KEY ([CompanyId], [CheckId]) REFERENCES [FinanceChecks] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceBankReconciliations_CompanyId_ReconciliationNumber] ON [FinanceBankReconciliations] ([CompanyId], [ReconciliationNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBankReconciliations_CompanyId_StatementId] ON [FinanceBankReconciliations] ([CompanyId], [StatementId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBankStatementLines_CompanyId_JournalId] ON [FinanceBankStatementLines] ([CompanyId], [JournalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBankStatementLines_CompanyId_JournalLineId] ON [FinanceBankStatementLines] ([CompanyId], [JournalLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceBankStatementLines_CompanyId_PaymentDocumentId] ON [FinanceBankStatementLines] ([CompanyId], [PaymentDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceBankStatementLines_CompanyId_StatementId_LineNumber] ON [FinanceBankStatementLines] ([CompanyId], [StatementId], [LineNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceBankStatements_CompanyId_BankAccountId_StatementNumber] ON [FinanceBankStatements] ([CompanyId], [BankAccountId], [StatementNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceCashboxes_CompanyId_Code] ON [FinanceCashboxes] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCashboxes_CompanyId_GeneralLedgerAccountId] ON [FinanceCashboxes] ([CompanyId], [GeneralLedgerAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCashTransactions_CompanyId_CashboxId] ON [FinanceCashTransactions] ([CompanyId], [CashboxId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCashTransactions_CompanyId_CounterCashboxId] ON [FinanceCashTransactions] ([CompanyId], [CounterCashboxId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCashTransactions_CompanyId_JournalId] ON [FinanceCashTransactions] ([CompanyId], [JournalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCashTransactions_CompanyId_JournalLineId] ON [FinanceCashTransactions] ([CompanyId], [JournalLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceCashTransactions_CompanyId_Number] ON [FinanceCashTransactions] ([CompanyId], [Number]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCashTransactions_CompanyId_PaymentDocumentId] ON [FinanceCashTransactions] ([CompanyId], [PaymentDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceCheckBooks_CompanyId_BankAccountId_BookNumber] ON [FinanceCheckBooks] ([CompanyId], [BankAccountId], [BookNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceChecks_CompanyId_BankAccountId_CheckNumber] ON [FinanceChecks] ([CompanyId], [BankAccountId], [CheckNumber]) WHERE [CheckBookId] IS NULL AND [BankAccountId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceChecks_CompanyId_CheckBookId_CheckNumber] ON [FinanceChecks] ([CompanyId], [CheckBookId], [CheckNumber]) WHERE [CheckBookId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceChecks_CompanyId_JournalId] ON [FinanceChecks] ([CompanyId], [JournalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceChecks_CompanyId_PaymentDocumentId] ON [FinanceChecks] ([CompanyId], [PaymentDocumentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceChecks_CompanyId_SayadNumber] ON [FinanceChecks] ([CompanyId], [SayadNumber]) WHERE [SayadNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceCheckStatusHistories_CompanyId_CheckId_ChangedAtUtc] ON [FinanceCheckStatusHistories] ([CompanyId], [CheckId], [ChangedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218180816_AddFinanceTreasuryOperationalFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218180816_AddFinanceTreasuryOperationalFoundation', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218182622_FinanceJournalSingleReversal'
)
BEGIN
    DROP INDEX [IX_FinanceJournals_CompanyId_ReversalOfJournalId] ON [FinanceJournals];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218182622_FinanceJournalSingleReversal'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceJournals_CompanyId_ReversalOfJournalId] ON [FinanceJournals] ([CompanyId], [ReversalOfJournalId]) WHERE [ReversalOfJournalId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218182622_FinanceJournalSingleReversal'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218182622_FinanceJournalSingleReversal', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    ALTER TABLE [FinanceJournalLines] ADD [DetailAccountId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceDetailAccounts] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [Code] nvarchar(80) NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Level] int NOT NULL,
        [ParentDetailAccountId] int NULL,
        [IsActive] bit NOT NULL,
        [RequiresReview] bit NOT NULL,
        [ReviewNote] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceDetailAccounts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceDetailAccounts_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_FinanceDetailAccounts_Level] CHECK ([Level] BETWEEN 1 AND 8),
        CONSTRAINT [FK_FinanceDetailAccounts_FinanceDetailAccounts_CompanyId_ParentDetailAccountId] FOREIGN KEY ([CompanyId], [ParentDetailAccountId]) REFERENCES [FinanceDetailAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE TABLE [FinanceAccountDetailMappings] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [FiscalPeriodId] int NOT NULL,
        [AccountId] int NOT NULL,
        [DetailAccountId] int NOT NULL,
        [IsRequired] bit NOT NULL,
        [SourceDetailAccountId] int NULL,
        [SourceFiscalPeriodId] int NULL,
        [RequiresReview] bit NOT NULL,
        [ReviewNote] nvarchar(1000) NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_FinanceAccountDetailMappings] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_FinanceAccountDetailMappings_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_FinanceAccountDetailMappings_FinanceAccounts_CompanyId_AccountId] FOREIGN KEY ([CompanyId], [AccountId]) REFERENCES [FinanceAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceAccountDetailMappings_FinanceDetailAccounts_CompanyId_DetailAccountId] FOREIGN KEY ([CompanyId], [DetailAccountId]) REFERENCES [FinanceDetailAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_FinanceAccountDetailMappings_FinanceFiscalPeriods_CompanyId_FiscalPeriodId] FOREIGN KEY ([CompanyId], [FiscalPeriodId]) REFERENCES [FinanceFiscalPeriods] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceJournalLines_CompanyId_DetailAccountId] ON [FinanceJournalLines] ([CompanyId], [DetailAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceAccountDetailMappings_CompanyId_AccountId] ON [FinanceAccountDetailMappings] ([CompanyId], [AccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceAccountDetailMappings_CompanyId_DetailAccountId] ON [FinanceAccountDetailMappings] ([CompanyId], [DetailAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceAccountDetailMappings_CompanyId_FiscalPeriodId_AccountId_DetailAccountId] ON [FinanceAccountDetailMappings] ([CompanyId], [FiscalPeriodId], [AccountId], [DetailAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE UNIQUE INDEX [IX_FinanceDetailAccounts_CompanyId_Code] ON [FinanceDetailAccounts] ([CompanyId], [Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    CREATE INDEX [IX_FinanceDetailAccounts_CompanyId_ParentDetailAccountId] ON [FinanceDetailAccounts] ([CompanyId], [ParentDetailAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    ALTER TABLE [FinanceJournalLines] ADD CONSTRAINT [FK_FinanceJournalLines_FinanceDetailAccounts_CompanyId_DetailAccountId] FOREIGN KEY ([CompanyId], [DetailAccountId]) REFERENCES [FinanceDetailAccounts] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192330_FinanceDetailLedgerFoundation'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218192330_FinanceDetailLedgerFoundation', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192906_FinanceDetailSourceIdentity'
)
BEGIN
    ALTER TABLE [FinanceDetailAccounts] ADD [SourceDetailAccountId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192906_FinanceDetailSourceIdentity'
)
BEGIN
    ALTER TABLE [FinanceDetailAccounts] ADD [SourceFiscalPeriodId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261218192906_FinanceDetailSourceIdentity'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261218192906_FinanceDetailSourceIdentity', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    CREATE TABLE [ProductionCostingSnapshots] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [Version] int NOT NULL,
        [Status] int NOT NULL,
        [ValuationMethod] int NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TotalCost] decimal(18,2) NOT NULL,
        [AllocatedCost] decimal(18,2) NOT NULL,
        [WorkInProcessCost] decimal(18,2) NOT NULL,
        [CalculatedByUserId] nvarchar(450) NOT NULL,
        [CalculatedAtUtc] datetime2 NOT NULL,
        [Notes] nvarchar(1000) NULL,
        CONSTRAINT [PK_ProductionCostingSnapshots] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductionCostingSnapshots_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_ProductionCostingSnapshots_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    CREATE TABLE [ProductionCostingSnapshotLines] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SnapshotId] bigint NOT NULL,
        [ProductionOrderId] bigint NOT NULL,
        [SourceType] nvarchar(40) NOT NULL,
        [SourceId] bigint NOT NULL,
        [Category] int NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [SourceAmount] decimal(18,2) NOT NULL,
        [AllocatedAmount] decimal(18,2) NOT NULL,
        [WorkInProcessAmount] decimal(18,2) NOT NULL,
        [FinishedLotId] bigint NULL,
        [OutputQuantity] decimal(18,6) NOT NULL,
        [UnitCost] decimal(18,6) NOT NULL,
        [Description] nvarchar(300) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ProductionCostingSnapshotLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductionCostingSnapshotLines_InventoryLots_CompanyId_FinishedLotId] FOREIGN KEY ([CompanyId], [FinishedLotId]) REFERENCES [InventoryLots] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductionCostingSnapshotLines_ProductionCostingSnapshots_CompanyId_SnapshotId] FOREIGN KEY ([CompanyId], [SnapshotId]) REFERENCES [ProductionCostingSnapshots] ([CompanyId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ProductionCostingSnapshotLines_ProductionOrders_CompanyId_ProductionOrderId] FOREIGN KEY ([CompanyId], [ProductionOrderId]) REFERENCES [ProductionOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    CREATE INDEX [IX_ProductionCostingSnapshotLines_CompanyId_FinishedLotId] ON [ProductionCostingSnapshotLines] ([CompanyId], [FinishedLotId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    CREATE INDEX [IX_ProductionCostingSnapshotLines_CompanyId_ProductionOrderId] ON [ProductionCostingSnapshotLines] ([CompanyId], [ProductionOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    CREATE INDEX [IX_ProductionCostingSnapshotLines_CompanyId_SnapshotId_FinishedLotId_SourceType_SourceId] ON [ProductionCostingSnapshotLines] ([CompanyId], [SnapshotId], [FinishedLotId], [SourceType], [SourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProductionCostingSnapshots_CompanyId_ProductionOrderId_Version] ON [ProductionCostingSnapshots] ([CompanyId], [ProductionOrderId], [Version]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219074300_AddProductionCostingSnapshots'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219074300_AddProductionCostingSnapshots', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219100828_AddCashboxToFinancePaymentDocuments'
)
BEGIN
    ALTER TABLE [FinancePaymentDocuments] ADD [CashboxId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219100828_AddCashboxToFinancePaymentDocuments'
)
BEGIN
    CREATE INDEX [IX_FinancePaymentDocuments_CompanyId_CashboxId] ON [FinancePaymentDocuments] ([CompanyId], [CashboxId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219100828_AddCashboxToFinancePaymentDocuments'
)
BEGIN
    ALTER TABLE [FinancePaymentDocuments] ADD CONSTRAINT [FK_FinancePaymentDocuments_FinanceCashboxes_CompanyId_CashboxId] FOREIGN KEY ([CompanyId], [CashboxId]) REFERENCES [FinanceCashboxes] ([CompanyId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219100828_AddCashboxToFinancePaymentDocuments'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219100828_AddCashboxToFinancePaymentDocuments', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219101809_EnforceSingleCashTransactionPerPayment'
)
BEGIN
    DROP INDEX [IX_FinanceCashTransactions_CompanyId_PaymentDocumentId] ON [FinanceCashTransactions];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219101809_EnforceSingleCashTransactionPerPayment'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_FinanceCashTransactions_CompanyId_PaymentDocumentId] ON [FinanceCashTransactions] ([CompanyId], [PaymentDocumentId]) WHERE [PaymentDocumentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219101809_EnforceSingleCashTransactionPerPayment'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219101809_EnforceSingleCashTransactionPerPayment', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219104509_AddDailyQuoteLibrary'
)
BEGIN
    CREATE TABLE [DailyQuotes] (
        [Id] bigint NOT NULL IDENTITY,
        [SourceId] nvarchar(120) NOT NULL,
        [Text] nvarchar(2000) NOT NULL,
        [Author] nvarchar(200) NOT NULL,
        [SourceName] nvarchar(100) NOT NULL,
        [SourceUrl] nvarchar(500) NOT NULL,
        [Language] nvarchar(8) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_DailyQuotes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219104509_AddDailyQuoteLibrary'
)
BEGIN
    CREATE INDEX [IX_DailyQuotes_IsActive_Id] ON [DailyQuotes] ([IsActive], [Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219104509_AddDailyQuoteLibrary'
)
BEGIN
    CREATE UNIQUE INDEX [IX_DailyQuotes_SourceId] ON [DailyQuotes] ([SourceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219104509_AddDailyQuoteLibrary'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219104509_AddDailyQuoteLibrary', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE TABLE [UmiMomDecisionApprovals] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SubjectType] nvarchar(80) NOT NULL,
        [SubjectId] int NOT NULL,
        [Decision] int NOT NULL,
        [ApproverUserId] nvarchar(450) NOT NULL,
        [ApproverRole] nvarchar(120) NOT NULL,
        [Reason] nvarchar(1000) NOT NULL,
        [DecidedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_UmiMomDecisionApprovals] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomDecisionApprovals_CompanyId_Id] UNIQUE ([CompanyId], [Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE TABLE [UmiMomMarketIntelligenceRecords] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductCode] nvarchar(80) NOT NULL,
        [ProductName] nvarchar(160) NOT NULL,
        [MarketSegment] nvarchar(120) NOT NULL,
        [RegionCode] nvarchar(40) NOT NULL,
        [UnitCode] nvarchar(40) NOT NULL,
        [ScenarioCode] nvarchar(20) NOT NULL,
        [PriceBasis] nvarchar(120) NOT NULL,
        [PeriodStart] date NOT NULL,
        [PeriodEnd] date NOT NULL,
        [ForecastQuantity] decimal(18,4) NOT NULL,
        [LowerQuantity] decimal(18,4) NOT NULL,
        [UpperQuantity] decimal(18,4) NOT NULL,
        [ExpectedNetPrice] decimal(18,4) NULL,
        [DataQualityScore] decimal(9,6) NOT NULL,
        [ValidUntilUtc] datetime2 NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [SourceName] nvarchar(120) NOT NULL,
        [SourceReference] nvarchar(500) NOT NULL,
        [ModelVersion] nvarchar(80) NOT NULL,
        [ConfidenceLevel] decimal(9,6) NULL,
        [ObservedAtUtc] datetime2 NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_UmiMomMarketIntelligenceRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomMarketIntelligenceRecords_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomMarketIntelligence_ForecastBand] CHECK ([LowerQuantity] >= 0 AND [ForecastQuantity] >= [LowerQuantity] AND [UpperQuantity] >= [ForecastQuantity] AND [PeriodEnd] >= [PeriodStart] AND [DataQualityScore] BETWEEN 0 AND 1 AND [ScenarioCode] IN ('BASE', 'LOW', 'HIGH', 'STRESS'))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE TABLE [UmiMomOrderEvaluations] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [SalesOrderId] int NULL,
        [CrmOpportunityId] int NULL,
        [EvaluationCode] nvarchar(40) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [Revenue] decimal(18,4) NOT NULL,
        [VariableMaterialCost] decimal(18,4) NOT NULL,
        [VariableLaborCost] decimal(18,4) NOT NULL,
        [VariableEnergyCost] decimal(18,4) NOT NULL,
        [OtherVariableCost] decimal(18,4) NOT NULL,
        [AttributableFixedCost] decimal(18,4) NOT NULL,
        [OpportunityCost] decimal(18,4) NOT NULL,
        [SharedOverheadDisclosure] decimal(18,4) NOT NULL,
        [ContributionMargin] decimal(18,4) NOT NULL,
        [IncrementalNetValue] decimal(18,4) NOT NULL,
        [BreakEvenQuantity] decimal(18,4) NOT NULL,
        [MarginOfSafetyPercent] decimal(18,4) NOT NULL,
        [NetPresentValue] decimal(18,4) NULL,
        [PeakCashDeficit] decimal(18,4) NULL,
        [WorkingCapitalNeed] decimal(18,4) NULL,
        [Status] int NOT NULL,
        [ModelVersion] nvarchar(80) NOT NULL,
        [AssumptionsJson] nvarchar(4000) NOT NULL,
        [CreatedByUserId] nvarchar(450) NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [EvaluatedAtUtc] datetime2 NULL,
        CONSTRAINT [PK_UmiMomOrderEvaluations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomOrderEvaluations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomOrderEvaluations_NonNegativeInputs] CHECK ([Revenue] >= 0 AND [VariableMaterialCost] >= 0 AND [VariableLaborCost] >= 0 AND [VariableEnergyCost] >= 0 AND [OtherVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [SharedOverheadDisclosure] >= 0),
        CONSTRAINT [FK_UmiMomOrderEvaluations_CrmOpportunities_CompanyId_CrmOpportunityId] FOREIGN KEY ([CompanyId], [CrmOpportunityId]) REFERENCES [CrmOpportunities] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UmiMomOrderEvaluations_SalesOrders_CompanyId_SalesOrderId] FOREIGN KEY ([CompanyId], [SalesOrderId]) REFERENCES [SalesOrders] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE TABLE [UmiMomOpportunityAssessments] (
        [Id] int NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [CrmOpportunityId] int NOT NULL,
        [MarketIntelligenceId] int NULL,
        [WinProbability] decimal(9,6) NOT NULL,
        [ExpectedRevenue] decimal(18,2) NOT NULL,
        [IncrementalVariableCost] decimal(18,2) NOT NULL,
        [AttributableFixedCost] decimal(18,2) NOT NULL,
        [OpportunityCost] decimal(18,2) NOT NULL,
        [ExpectedValue] decimal(18,2) NOT NULL,
        [ActionPriorityScore] decimal(9,4) NOT NULL,
        [GateStatus] int NOT NULL,
        [GateReason] nvarchar(1000) NULL,
        [FeatureSnapshotJson] nvarchar(4000) NOT NULL,
        [ModelVersion] nvarchar(80) NOT NULL,
        [AssessedByUserId] nvarchar(450) NOT NULL,
        [AssessedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_UmiMomOpportunityAssessments] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomOpportunityAssessments_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomOpportunityAssessments_Ranges] CHECK ([WinProbability] BETWEEN 0 AND 1 AND [ActionPriorityScore] BETWEEN 0 AND 100 AND [ExpectedRevenue] >= 0 AND [IncrementalVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0),
        CONSTRAINT [FK_UmiMomOpportunityAssessments_CrmOpportunities_CompanyId_CrmOpportunityId] FOREIGN KEY ([CompanyId], [CrmOpportunityId]) REFERENCES [CrmOpportunities] ([CompanyId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UmiMomOpportunityAssessments_UmiMomMarketIntelligenceRecords_CompanyId_MarketIntelligenceId] FOREIGN KEY ([CompanyId], [MarketIntelligenceId]) REFERENCES [UmiMomMarketIntelligenceRecords] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE TABLE [UmiMomCashFlowProjections] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [EvaluationId] int NOT NULL,
        [PeriodNumber] int NOT NULL,
        [ScenarioCode] nvarchar(40) NOT NULL,
        [OpeningCash] decimal(18,2) NOT NULL,
        [CertainInflows] decimal(18,2) NOT NULL,
        [ProbabilisticInflows] decimal(18,2) NOT NULL,
        [Outflows] decimal(18,2) NOT NULL,
        [ClosingCash] decimal(18,2) NOT NULL,
        [DiscountRate] decimal(18,2) NOT NULL,
        [DiscountedNetCashFlow] decimal(18,2) NOT NULL,
        CONSTRAINT [PK_UmiMomCashFlowProjections] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomCashFlowProjections_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomCashFlowProjections_Period] CHECK ([PeriodNumber] >= 0),
        CONSTRAINT [FK_UmiMomCashFlowProjections_UmiMomOrderEvaluations_CompanyId_EvaluationId] FOREIGN KEY ([CompanyId], [EvaluationId]) REFERENCES [UmiMomOrderEvaluations] ([CompanyId], [Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomCashFlowProjections_CompanyId_EvaluationId_ScenarioCode_PeriodNumber] ON [UmiMomCashFlowProjections] ([CompanyId], [EvaluationId], [ScenarioCode], [PeriodNumber]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE INDEX [IX_UmiMomDecisionApprovals_CompanyId_SubjectType_SubjectId_DecidedAtUtc] ON [UmiMomDecisionApprovals] ([CompanyId], [SubjectType], [SubjectId], [DecidedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomMarketIntelligenceRecords_CompanyId_ProductCode_MarketSegment_PeriodStart_ModelVersion_ScenarioCode] ON [UmiMomMarketIntelligenceRecords] ([CompanyId], [ProductCode], [MarketSegment], [PeriodStart], [ModelVersion], [ScenarioCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE INDEX [IX_UmiMomOpportunityAssessments_CompanyId_CrmOpportunityId_AssessedAtUtc] ON [UmiMomOpportunityAssessments] ([CompanyId], [CrmOpportunityId], [AssessedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE INDEX [IX_UmiMomOpportunityAssessments_CompanyId_MarketIntelligenceId] ON [UmiMomOpportunityAssessments] ([CompanyId], [MarketIntelligenceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE INDEX [IX_UmiMomOrderEvaluations_CompanyId_CrmOpportunityId] ON [UmiMomOrderEvaluations] ([CompanyId], [CrmOpportunityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomOrderEvaluations_CompanyId_EvaluationCode] ON [UmiMomOrderEvaluations] ([CompanyId], [EvaluationCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE INDEX [IX_UmiMomOrderEvaluations_CompanyId_SalesOrderId] ON [UmiMomOrderEvaluations] ([CompanyId], [SalesOrderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    CREATE INDEX [IX_UmiMomOrderEvaluations_CompanyId_Status_CreatedAtUtc] ON [UmiMomOrderEvaluations] ([CompanyId], [Status], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219155010_UmiMomFoundationM01M02'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219155010_UmiMomFoundationM01M02', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161134_UmiMomEconomicRiskCost'
)
BEGIN
    ALTER TABLE [UmiMomOrderEvaluations] DROP CONSTRAINT [CK_UmiMomOrderEvaluations_NonNegativeInputs];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161134_UmiMomEconomicRiskCost'
)
BEGIN
    ALTER TABLE [UmiMomOrderEvaluations] ADD [ExpectedRiskLoss] decimal(18,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161134_UmiMomEconomicRiskCost'
)
BEGIN
    ALTER TABLE [UmiMomOrderEvaluations] ADD [IncrementalFinanceCost] decimal(18,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161134_UmiMomEconomicRiskCost'
)
BEGIN
    EXEC(N'ALTER TABLE [UmiMomOrderEvaluations] ADD CONSTRAINT [CK_UmiMomOrderEvaluations_NonNegativeInputs] CHECK ([Revenue] >= 0 AND [VariableMaterialCost] >= 0 AND [VariableLaborCost] >= 0 AND [VariableEnergyCost] >= 0 AND [OtherVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [IncrementalFinanceCost] >= 0 AND [ExpectedRiskLoss] >= 0 AND [SharedOverheadDisclosure] >= 0)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161134_UmiMomEconomicRiskCost'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219161134_UmiMomEconomicRiskCost', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT [CK_UmiMomCashFlowProjections_Period];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'ProbabilisticInflows');
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [ProbabilisticInflows] decimal(18,4) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'Outflows');
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [Outflows] decimal(18,4) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'OpeningCash');
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [OpeningCash] decimal(18,4) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'DiscountedNetCashFlow');
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [DiscountedNetCashFlow] decimal(18,4) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'DiscountRate');
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [DiscountRate] decimal(18,8) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'ClosingCash');
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [ClosingCash] decimal(18,4) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME([d].[name])
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[UmiMomCashFlowProjections]') AND [c].[name] = N'CertainInflows');
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [UmiMomCashFlowProjections] ALTER COLUMN [CertainInflows] decimal(18,4) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    EXEC(N'ALTER TABLE [UmiMomCashFlowProjections] ADD CONSTRAINT [CK_UmiMomCashFlowProjections_Period] CHECK ([PeriodNumber] >= 1 AND [CertainInflows] >= 0 AND [ProbabilisticInflows] >= 0 AND [Outflows] >= 0 AND [DiscountRate] > -1)');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219161852_UmiMomCashFlowPrecision'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219161852_UmiMomCashFlowPrecision', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219162714_UmiMomMarketHistoryPrice'
)
BEGIN
    CREATE TABLE [UmiMomPriceObservations] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductCode] nvarchar(80) NOT NULL,
        [GradeSpecification] nvarchar(120) NOT NULL,
        [GeographyCode] nvarchar(40) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [ObservedOn] date NOT NULL,
        [ObservedUnitPrice] decimal(18,4) NOT NULL,
        [DeliveryTerms] nvarchar(120) NOT NULL,
        [PaymentTerms] nvarchar(120) NOT NULL,
        [VolumeQuantity] decimal(18,4) NULL,
        [UnitCode] nvarchar(40) NOT NULL,
        [SourceName] nvarchar(120) NOT NULL,
        [SourceReference] nvarchar(500) NOT NULL,
        [RecordedAtUtc] datetime2 NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_UmiMomPriceObservations] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomPriceObservations_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomPriceObservations_Valid] CHECK ([ObservedUnitPrice] > 0 AND ([VolumeQuantity] IS NULL OR [VolumeQuantity] > 0))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219162714_UmiMomMarketHistoryPrice'
)
BEGIN
    CREATE TABLE [UmiMomSalesHistoryRecords] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [ProductCode] nvarchar(80) NOT NULL,
        [MarketSegment] nvarchar(120) NOT NULL,
        [RegionCode] nvarchar(40) NOT NULL,
        [UnitCode] nvarchar(40) NOT NULL,
        [PeriodStart] date NOT NULL,
        [PeriodEnd] date NOT NULL,
        [SoldQuantity] decimal(18,4) NOT NULL,
        [WasCapacityConstrained] bit NOT NULL,
        [DataQualityScore] decimal(9,6) NOT NULL,
        [NetUnitPrice] decimal(18,4) NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [SourceName] nvarchar(120) NOT NULL,
        [SourceReference] nvarchar(500) NOT NULL,
        [ImportedAtUtc] datetime2 NOT NULL,
        [ImportedByUserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_UmiMomSalesHistoryRecords] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_UmiMomSalesHistoryRecords_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [CK_UmiMomSalesHistory_Valid] CHECK ([SoldQuantity] >= 0 AND ([NetUnitPrice] IS NULL OR [NetUnitPrice] >= 0) AND [DataQualityScore] BETWEEN 0 AND 1 AND [PeriodEnd] >= [PeriodStart])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219162714_UmiMomMarketHistoryPrice'
)
BEGIN
    CREATE INDEX [IX_UmiMomPriceObservations_CompanyId_ProductCode_GradeSpecification_GeographyCode_CurrencyCode_ObservedOn] ON [UmiMomPriceObservations] ([CompanyId], [ProductCode], [GradeSpecification], [GeographyCode], [CurrencyCode], [ObservedOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219162714_UmiMomMarketHistoryPrice'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UmiMomSalesHistoryRecords_CompanyId_ProductCode_MarketSegment_RegionCode_PeriodStart] ON [UmiMomSalesHistoryRecords] ([CompanyId], [ProductCode], [MarketSegment], [RegionCode], [PeriodStart]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219162714_UmiMomMarketHistoryPrice'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219162714_UmiMomMarketHistoryPrice', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [BacktestObservationCount] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [ForecastBias] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [ForecastMae] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [ForecastRmse] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [ForecastWape] decimal(18,6) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [TrainingDataSnapshotHash] nvarchar(64) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    ALTER TABLE [UmiMomMarketIntelligenceRecords] ADD [TrainingObservationCount] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163323_UmiMomForecastAuditMetrics'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219163323_UmiMomForecastAuditMetrics', N'10.0.16');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163926_UmiMomCrmOpportunityStageEvents'
)
BEGIN
    CREATE TABLE [CrmOpportunityStageEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [CompanyId] int NOT NULL,
        [OpportunityId] int NOT NULL,
        [FromStage] int NULL,
        [ToStage] int NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        [ChangedByUserId] nvarchar(450) NOT NULL,
        [LossReason] nvarchar(500) NOT NULL,
        [AmountSnapshot] decimal(18,2) NULL,
        [CurrencyCodeSnapshot] nvarchar(3) NULL,
        [ProbabilityPercentSnapshot] int NOT NULL,
        [ExpectedCloseAtUtcSnapshot] datetime2 NULL,
        [SourceSnapshot] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_CrmOpportunityStageEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_CrmOpportunityStageEvents_CompanyId_Id] UNIQUE ([CompanyId], [Id]),
        CONSTRAINT [FK_CrmOpportunityStageEvents_CrmOpportunities_CompanyId_OpportunityId] FOREIGN KEY ([CompanyId], [OpportunityId]) REFERENCES [CrmOpportunities] ([CompanyId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163926_UmiMomCrmOpportunityStageEvents'
)
BEGIN
    CREATE INDEX [IX_CrmOpportunityStageEvents_CompanyId_OpportunityId_OccurredAtUtc] ON [CrmOpportunityStageEvents] ([CompanyId], [OpportunityId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261219163926_UmiMomCrmOpportunityStageEvents'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261219163926_UmiMomCrmOpportunityStageEvents', N'10.0.16');
END;

COMMIT;
GO

