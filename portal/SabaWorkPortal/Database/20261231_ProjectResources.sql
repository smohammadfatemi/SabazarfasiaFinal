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
