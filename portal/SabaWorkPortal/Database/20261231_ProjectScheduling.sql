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
