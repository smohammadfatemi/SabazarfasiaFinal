/* DEPRECATED for current installs: ProjectMembers is already included in InitialPortal.sql. Do not run this patch on a fresh database created by the current EF migration. Kept only as a historical patch reference for separately reviewed legacy-database upgrades. */
/* Tenant-scoped project team membership. Take a database backup before applying. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;

/* Ensure the referenced tenant/project pair is a candidate key for the composite FK. */
IF NOT EXISTS
(
    SELECT 1 FROM sys.indexes
    WHERE object_id = OBJECT_ID('dbo.Projects')
      AND name = 'UX_Projects_CompanyId_Id'
)
    CREATE UNIQUE INDEX UX_Projects_CompanyId_Id ON dbo.Projects(CompanyId, Id);

IF OBJECT_ID('dbo.ProjectMembers','U') IS NULL
BEGIN
    CREATE TABLE dbo.ProjectMembers
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_ProjectMembers PRIMARY KEY,
        CompanyId int NOT NULL,
        ProjectId int NOT NULL,
        UserId nvarchar(450) NOT NULL,
        AddedByUserId nvarchar(450) NOT NULL,
        AddedAt datetime2 NOT NULL CONSTRAINT DF_ProjectMembers_AddedAt DEFAULT SYSUTCDATETIME(),
        CONSTRAINT FK_ProjectMembers_Projects_CompanyId_ProjectId
            FOREIGN KEY (CompanyId, ProjectId)
            REFERENCES dbo.Projects(CompanyId, Id)
            ON DELETE CASCADE
    );

    CREATE UNIQUE INDEX UX_ProjectMembers_Company_Project_User
        ON dbo.ProjectMembers(CompanyId, ProjectId, UserId);
    CREATE INDEX IX_ProjectMembers_Company_User
        ON dbo.ProjectMembers(CompanyId, UserId);
END;

/* Existing project owners become initial team members during rollout. */
INSERT INTO dbo.ProjectMembers (CompanyId, ProjectId, UserId, AddedByUserId, AddedAt)
SELECT p.CompanyId, p.Id, p.OwnerId, p.OwnerId, SYSUTCDATETIME()
FROM dbo.Projects AS p
WHERE NOT EXISTS
(
    SELECT 1
    FROM dbo.ProjectMembers AS pm
    WHERE pm.CompanyId = p.CompanyId
      AND pm.ProjectId = p.Id
      AND pm.UserId = p.OwnerId
);

COMMIT TRANSACTION;
