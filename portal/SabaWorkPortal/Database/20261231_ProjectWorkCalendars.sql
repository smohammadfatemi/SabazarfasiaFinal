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
