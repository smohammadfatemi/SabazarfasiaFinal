/*
  Safety preflight: this baseline script is for an empty database only.
  Re-running is allowed only after this exact migration is recorded.
*/
IF NOT EXISTS
(
    SELECT 1
    FROM sys.tables
    WHERE name = N'__EFMigrationsHistory'
      AND schema_id = SCHEMA_ID(N'dbo')
)
BEGIN
    IF EXISTS
    (
        SELECT 1
        FROM sys.tables
        WHERE is_ms_shipped = 0
    )
        THROW 51000, 'InitialPortal.sql requires an empty database. Existing user tables were found; stop and prepare a reviewed upgrade plan.', 1;
END
ELSE IF NOT EXISTS
(
    SELECT 1
    FROM dbo.__EFMigrationsHistory
    WHERE MigrationId = N'20261130084651_InitialPortal'
)
AND EXISTS
(
    SELECT 1
    FROM sys.tables
    WHERE is_ms_shipped = 0
      AND NOT (name = N'__EFMigrationsHistory' AND schema_id = SCHEMA_ID(N'dbo'))
)
    THROW 51000, 'InitialPortal.sql found existing tables without its baseline migration record. Stop and prepare a reviewed upgrade plan.', 1;
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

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
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Companies_Code] ON [Companies] ([Code]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_CompanyMemberships_CompanyId] ON [CompanyMemberships] ([CompanyId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CompanyMemberships_UserId_CompanyId] ON [CompanyMemberships] ([UserId], [CompanyId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CompanyModuleSettings_CompanyId_ModuleKey] ON [CompanyModuleSettings] ([CompanyId], [ModuleKey]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_DirectMessages_CompanyId_SenderId_RecipientId_SentAt] ON [DirectMessages] ([CompanyId], [SenderId], [RecipientId], [SentAt]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_MessageAttachments_CompanyId_MessageId] ON [MessageAttachments] ([CompanyId], [MessageId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ProjectMembers_CompanyId_ProjectId_UserId] ON [ProjectMembers] ([CompanyId], [ProjectId], [UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    CREATE INDEX [IX_ProjectTasks_CompanyId_ProjectId] ON [ProjectTasks] ([CompanyId], [ProjectId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261130084651_InitialPortal'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261130084651_InitialPortal', N'8.0.11');
END;
GO

COMMIT;
GO



/* Project-control schema for fresh databases. Existing installations must run 20261208_ProjectControl.sql after backup. */
/*
  Project control module schema upgrade.
  Safe to run once on the existing Portal database after taking a verified backup.
  Creates only new tenant-scoped project-control tables; it does not alter existing records.
  The application must not be deployed with project-control pages enabled until this script succeeds.
*/
SET XACT_ABORT ON;
IF OBJECT_ID(N'dbo.Projects', N'U') IS NULL
    THROW 51020, 'Project control upgrade requires the existing dbo.Projects table.', 1;
IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
    THROW 51021, 'Portal migration history is missing; stop and review the database baseline.', 1;
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261130084651_InitialPortal')
    THROW 51022, 'Portal baseline migration record was not found; stop and review the database baseline.', 1;

BEGIN TRANSACTION;

IF OBJECT_ID(N'dbo.ProjectPhases', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectPhases (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectPhases PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        Name nvarchar(140) NOT NULL,
        Description nvarchar(2000) NOT NULL,
        SequenceOrder int NOT NULL,
        PlannedStart datetime2 NOT NULL,
        PlannedEnd datetime2 NOT NULL,
        ActualStart datetime2 NULL,
        ActualEnd datetime2 NULL,
        ProgressPercent int NOT NULL,
        Status nvarchar(max) NOT NULL,
        OwnerUserId nvarchar(450) NOT NULL,
        CONSTRAINT AK_ProjectPhases_CompanyId_Id UNIQUE (CompanyId, Id),
        CONSTRAINT FK_ProjectPhases_Projects_CompanyId_ProjectId FOREIGN KEY (CompanyId, ProjectId)
            REFERENCES dbo.Projects(CompanyId, Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_ProjectPhases_CompanyId_ProjectId_SequenceOrder ON dbo.ProjectPhases(CompanyId, ProjectId, SequenceOrder);
END;

IF OBJECT_ID(N'dbo.ProjectMilestones', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectMilestones (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectMilestones PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        PhaseId int NULL,
        Title nvarchar(160) NOT NULL,
        Description nvarchar(1000) NOT NULL,
        PlannedAt datetime2 NOT NULL,
        CompletedAt datetime2 NULL,
        OwnerUserId nvarchar(450) NOT NULL,
        CONSTRAINT FK_ProjectMilestones_Projects_CompanyId_ProjectId FOREIGN KEY (CompanyId, ProjectId)
            REFERENCES dbo.Projects(CompanyId, Id) ON DELETE CASCADE,
        CONSTRAINT FK_ProjectMilestones_ProjectPhases_CompanyId_PhaseId FOREIGN KEY (CompanyId, PhaseId)
            REFERENCES dbo.ProjectPhases(CompanyId, Id)
    );
    CREATE INDEX IX_ProjectMilestones_CompanyId_ProjectId_PlannedAt ON dbo.ProjectMilestones(CompanyId, ProjectId, PlannedAt);
END;

IF OBJECT_ID(N'dbo.ProjectRisks', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectRisks (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectRisks PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        Title nvarchar(160) NOT NULL,
        Description nvarchar(2000) NOT NULL,
        Probability int NOT NULL,
        Impact int NOT NULL,
        ResponsePlan nvarchar(2000) NOT NULL,
        OwnerUserId nvarchar(450) NOT NULL,
        Status nvarchar(32) NOT NULL,
        IdentifiedAt datetime2 NOT NULL,
        ReviewAt datetime2 NULL,
        CONSTRAINT FK_ProjectRisks_Projects_CompanyId_ProjectId FOREIGN KEY (CompanyId, ProjectId)
            REFERENCES dbo.Projects(CompanyId, Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_ProjectRisks_CompanyId_ProjectId_Status_Impact_Probability ON dbo.ProjectRisks(CompanyId, ProjectId, Status, Impact, Probability);
END;

IF OBJECT_ID(N'dbo.ProjectBaselines', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectBaselines (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectBaselines PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        Version int NOT NULL,
        Name nvarchar(140) NOT NULL,
        BaselineStart datetime2 NOT NULL,
        BaselineEnd datetime2 NULL,
        ApprovedBudget decimal(18,2) NOT NULL,
        CurrencyCode nvarchar(3) NOT NULL,
        Notes nvarchar(2000) NOT NULL,
        CreatedByUserId nvarchar(450) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        IsCurrent bit NOT NULL,
        CONSTRAINT FK_ProjectBaselines_Projects_CompanyId_ProjectId FOREIGN KEY (CompanyId, ProjectId)
            REFERENCES dbo.Projects(CompanyId, Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_ProjectBaselines_CompanyId_ProjectId_Version ON dbo.ProjectBaselines(CompanyId, ProjectId, Version);
    CREATE UNIQUE INDEX IX_ProjectBaselines_CompanyId_ProjectId ON dbo.ProjectBaselines(CompanyId, ProjectId) WHERE IsCurrent = 1;
END;

IF OBJECT_ID(N'dbo.ProjectProgressReports', N'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectProgressReports (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectProgressReports PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        ReportDate datetime2 NOT NULL,
        PlannedPercent int NOT NULL,
        ActualPercent int NOT NULL,
        ActualCost decimal(18,2) NOT NULL,
        CurrencyCode nvarchar(3) NOT NULL,
        Notes nvarchar(2000) NOT NULL,
        ReportedByUserId nvarchar(450) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL,
        CONSTRAINT FK_ProjectProgressReports_Projects_CompanyId_ProjectId FOREIGN KEY (CompanyId, ProjectId)
            REFERENCES dbo.Projects(CompanyId, Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_ProjectProgressReports_CompanyId_ProjectId_ReportDate ON dbo.ProjectProgressReports(CompanyId, ProjectId, ReportDate);
END;

IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261208070928_AddProjectControl')
    INSERT INTO dbo.__EFMigrationsHistory(MigrationId, ProductVersion)
    VALUES (N'20261208070928_AddProjectControl', N'10.0.15');

COMMIT TRANSACTION;


/*
  Project scheduling schema upgrade.
  Additive and idempotent: existing task rows and IDs are preserved.
  Run only after a verified database backup.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.ProjectTasks', 'PlannedStartAt') IS NULL
    ALTER TABLE dbo.ProjectTasks ADD PlannedStartAt datetime2 NULL;
IF COL_LENGTH('dbo.ProjectTasks', 'DurationWorkingDays') IS NULL
    ALTER TABLE dbo.ProjectTasks ADD DurationWorkingDays int NOT NULL
        CONSTRAINT DF_ProjectTasks_DurationWorkingDays DEFAULT (1) WITH VALUES;
IF COL_LENGTH('dbo.ProjectTasks', 'ActualStartAt') IS NULL
    ALTER TABLE dbo.ProjectTasks ADD ActualStartAt datetime2 NULL;
IF COL_LENGTH('dbo.ProjectTasks', 'ActualFinishAt') IS NULL
    ALTER TABLE dbo.ProjectTasks ADD ActualFinishAt datetime2 NULL;
IF COL_LENGTH('dbo.ProjectTasks', 'ProgressPercent') IS NULL
    ALTER TABLE dbo.ProjectTasks ADD ProgressPercent int NOT NULL
        CONSTRAINT DF_ProjectTasks_ProgressPercent DEFAULT (0) WITH VALUES;


GO

IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = 'AK_ProjectTasks_CompanyId_ProjectId_Id')
    ALTER TABLE dbo.ProjectTasks ADD CONSTRAINT AK_ProjectTasks_CompanyId_ProjectId_Id
        UNIQUE (CompanyId, ProjectId, Id);


GO

IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_ProjectTasks_DurationWorkingDays')
    ALTER TABLE dbo.ProjectTasks ADD CONSTRAINT CK_ProjectTasks_DurationWorkingDays
        CHECK (DurationWorkingDays BETWEEN 1 AND 100000);
IF NOT EXISTS (SELECT 1 FROM sys.check_constraints WHERE name = 'CK_ProjectTasks_ProgressPercent')
    ALTER TABLE dbo.ProjectTasks ADD CONSTRAINT CK_ProjectTasks_ProgressPercent
        CHECK (ProgressPercent BETWEEN 0 AND 100);


GO

IF OBJECT_ID('dbo.ProjectTaskDependencies', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectTaskDependencies
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectTaskDependencies PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        PredecessorTaskId int NOT NULL,
        SuccessorTaskId int NOT NULL,
        Type nvarchar(24) NOT NULL CONSTRAINT DF_ProjectTaskDependencies_Type DEFAULT ('FinishToStart'),
        LagWorkingDays int NOT NULL CONSTRAINT DF_ProjectTaskDependencies_LagWorkingDays DEFAULT (0),
        CreatedByUserId nvarchar(450) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ProjectTaskDependencies_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_ProjectTaskDependencies_Type CHECK (Type IN ('FinishToStart','StartToStart','FinishToFinish','StartToFinish')),
        CONSTRAINT CK_ProjectTaskDependencies_NotSelf CHECK (PredecessorTaskId <> SuccessorTaskId),
        CONSTRAINT FK_ProjectTaskDependencies_Projects_CompanyId_ProjectId
            FOREIGN KEY (CompanyId, ProjectId) REFERENCES dbo.Projects (CompanyId, Id) ON DELETE CASCADE,
        CONSTRAINT FK_ProjectTaskDependencies_ProjectTasks_Predecessor
            FOREIGN KEY (CompanyId, ProjectId, PredecessorTaskId)
            REFERENCES dbo.ProjectTasks (CompanyId, ProjectId, Id) ON DELETE CASCADE,
        CONSTRAINT FK_ProjectTaskDependencies_ProjectTasks_Successor
            FOREIGN KEY (CompanyId, ProjectId, SuccessorTaskId)
            REFERENCES dbo.ProjectTasks (CompanyId, ProjectId, Id) ON DELETE NO ACTION
    );
END;


GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID('dbo.ProjectTaskDependencies') AND name = 'IX_ProjectTaskDependencies_CompanyId_ProjectId_PredecessorTaskId_SuccessorTaskId')
    CREATE UNIQUE INDEX IX_ProjectTaskDependencies_CompanyId_ProjectId_PredecessorTaskId_SuccessorTaskId
        ON dbo.ProjectTaskDependencies (CompanyId, ProjectId, PredecessorTaskId, SuccessorTaskId);

GO
COMMIT TRANSACTION;
GO


/*
  Project work calendars and date exceptions.
  Additive, tenant-scoped schema. Apply after a verified database backup.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
IF OBJECT_ID('dbo.ProjectWorkCalendars', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectWorkCalendars
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectWorkCalendars PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        Name nvarchar(100) NOT NULL,
        NonWorkingDaysCsv nvarchar(80) NOT NULL CONSTRAINT DF_ProjectWorkCalendars_NonWorkingDaysCsv DEFAULT ('Friday'),
        WorkMinutesPerDay int NOT NULL CONSTRAINT DF_ProjectWorkCalendars_WorkMinutesPerDay DEFAULT (480),
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ProjectWorkCalendars_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        UpdatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ProjectWorkCalendars_UpdatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT AK_ProjectWorkCalendars_CompanyId_Id UNIQUE (CompanyId, Id),
        CONSTRAINT CK_ProjectWorkCalendars_WorkMinutes CHECK (WorkMinutesPerDay BETWEEN 1 AND 1440),
        CONSTRAINT FK_ProjectWorkCalendars_Projects_CompanyId_ProjectId
            FOREIGN KEY (CompanyId, ProjectId) REFERENCES dbo.Projects (CompanyId, Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_ProjectWorkCalendars_CompanyId_ProjectId
        ON dbo.ProjectWorkCalendars (CompanyId, ProjectId);
END;
GO
IF OBJECT_ID('dbo.ProjectCalendarExceptions', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectCalendarExceptions
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectCalendarExceptions PRIMARY KEY,
        CompanyId int NOT NULL,
        CalendarId int NOT NULL,
        [Date] date NOT NULL,
        IsWorkingDay bit NOT NULL CONSTRAINT DF_ProjectCalendarExceptions_IsWorkingDay DEFAULT (0),
        Name nvarchar(120) NOT NULL,
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ProjectCalendarExceptions_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT FK_ProjectCalendarExceptions_ProjectWorkCalendars_CompanyId_CalendarId
            FOREIGN KEY (CompanyId, CalendarId) REFERENCES dbo.ProjectWorkCalendars (CompanyId, Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_ProjectCalendarExceptions_CompanyId_CalendarId_Date
        ON dbo.ProjectCalendarExceptions (CompanyId, CalendarId, [Date]);
END;
GO
COMMIT TRANSACTION;
GO

/*
  Project resources and task assignments.
  Additive, tenant-scoped schema. Apply after a verified database backup.
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;
GO
IF OBJECT_ID('dbo.ProjectResources', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectResources
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectResources PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        Code nvarchar(40) NOT NULL,
        Name nvarchar(160) NOT NULL,
        ResourceType nvarchar(16) NOT NULL CONSTRAINT DF_ProjectResources_ResourceType DEFAULT ('Work'),
        UserId nvarchar(450) NULL,
        MaxUnitsPercent int NOT NULL CONSTRAINT DF_ProjectResources_MaxUnitsPercent DEFAULT (100),
        StandardRate decimal(18,2) NOT NULL CONSTRAINT DF_ProjectResources_StandardRate DEFAULT (0),
        OvertimeRate decimal(18,2) NOT NULL CONSTRAINT DF_ProjectResources_OvertimeRate DEFAULT (0),
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ProjectResources_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT AK_ProjectResources_CompanyId_Id UNIQUE (CompanyId, Id),
        CONSTRAINT AK_ProjectResources_CompanyId_ProjectId_Id UNIQUE (CompanyId, ProjectId, Id),
        CONSTRAINT CK_ProjectResources_Type CHECK (ResourceType IN ('Work','Material','Cost')),
        CONSTRAINT CK_ProjectResources_MaxUnits CHECK (MaxUnitsPercent BETWEEN 1 AND 10000),
        CONSTRAINT FK_ProjectResources_Projects_CompanyId_ProjectId
            FOREIGN KEY (CompanyId, ProjectId) REFERENCES dbo.Projects (CompanyId, Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_ProjectResources_CompanyId_ProjectId_Code
        ON dbo.ProjectResources (CompanyId, ProjectId, Code);
END;
GO
IF OBJECT_ID('dbo.ProjectTaskAssignments', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectTaskAssignments
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectTaskAssignments PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        TaskId int NOT NULL,
        ResourceId int NOT NULL,
        UnitsPercent int NOT NULL CONSTRAINT DF_ProjectTaskAssignments_UnitsPercent DEFAULT (100),
        WorkHours decimal(18,2) NOT NULL CONSTRAINT DF_ProjectTaskAssignments_WorkHours DEFAULT (0),
        CreatedAtUtc datetime2 NOT NULL CONSTRAINT DF_ProjectTaskAssignments_CreatedAtUtc DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT CK_ProjectTaskAssignments_Units CHECK (UnitsPercent BETWEEN 1 AND 10000),
        CONSTRAINT CK_ProjectTaskAssignments_WorkHours CHECK (WorkHours >= 0),
        CONSTRAINT FK_ProjectTaskAssignments_ProjectTasks
            FOREIGN KEY (CompanyId, ProjectId, TaskId)
            REFERENCES dbo.ProjectTasks (CompanyId, ProjectId, Id) ON DELETE CASCADE,
        CONSTRAINT FK_ProjectTaskAssignments_ProjectResources
            FOREIGN KEY (CompanyId, ProjectId, ResourceId)
            REFERENCES dbo.ProjectResources (CompanyId, ProjectId, Id) ON DELETE CASCADE
    );
    CREATE UNIQUE INDEX IX_ProjectTaskAssignments_CompanyId_ProjectId_TaskId_ResourceId
        ON dbo.ProjectTaskAssignments (CompanyId, ProjectId, TaskId, ResourceId);
END;
GO
COMMIT TRANSACTION;
GO
