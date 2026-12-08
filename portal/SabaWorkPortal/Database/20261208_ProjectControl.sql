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
