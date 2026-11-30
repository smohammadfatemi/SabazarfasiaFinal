/* DEPRECATED for current installs: ProfilePhotoPath and Notifications are already included in InitialPortal.sql under the current EF model table names. Do not run this patch on a fresh database created by the current EF migration. Historical reference only. */
/*
  Saba Work Portal schema patch: profile photo and notification center.
  Execute only after the base Identity/portal database has been created.
  Safe to re-run (column/table existence checks).
*/
SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF COL_LENGTH('dbo.AspNetUsers', 'ProfilePhotoPath') IS NULL
    ALTER TABLE dbo.AspNetUsers ADD ProfilePhotoPath nvarchar(max) NULL;

IF OBJECT_ID('dbo.PortalNotifications', 'U') IS NULL
BEGIN
    CREATE TABLE dbo.PortalNotifications
    (
        Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalNotifications PRIMARY KEY,
        CompanyId int NOT NULL,
        UserId nvarchar(450) NOT NULL,
        Title nvarchar(max) NOT NULL,
        Message nvarchar(max) NOT NULL,
        Link nvarchar(max) NULL,
        CreatedAt datetime2 NOT NULL,
        ReadAt datetime2 NULL,
        CONSTRAINT FK_PortalNotifications_AspNetUsers_UserId
            FOREIGN KEY (UserId) REFERENCES dbo.AspNetUsers(Id) ON DELETE CASCADE
    );
    CREATE INDEX IX_PortalNotifications_CompanyId_UserId_CreatedAt
        ON dbo.PortalNotifications(CompanyId, UserId, CreatedAt DESC);
    CREATE INDEX IX_PortalNotifications_UserId_ReadAt
        ON dbo.PortalNotifications(UserId, ReadAt);
END;

COMMIT TRANSACTION;
