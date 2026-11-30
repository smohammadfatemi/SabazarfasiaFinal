/* DEPRECATED for current installs: ActivityLogs is already included in InitialPortal.sql under the current EF model table name. Do not run this patch on a fresh database created by the current EF migration. Historical reference only. */
/* User activity audit schema: run only after DB backup. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.PortalActivityLogs','U') IS NULL
BEGIN
 CREATE TABLE dbo.PortalActivityLogs(
  Id bigint IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalActivityLogs PRIMARY KEY,
  CompanyId int NOT NULL,
  UserId nvarchar(450) NOT NULL,
  ActionKey nvarchar(100) NOT NULL,
  Description nvarchar(500) NOT NULL,
  EntityType nvarchar(100) NULL,
  EntityId nvarchar(160) NULL,
  OccurredAt datetime2 NOT NULL
 );
 CREATE INDEX IX_PortalActivityLogs_Company_User_Date
  ON dbo.PortalActivityLogs(CompanyId,UserId,OccurredAt DESC);
 CREATE INDEX IX_PortalActivityLogs_Company_Date
  ON dbo.PortalActivityLogs(CompanyId,OccurredAt DESC);
END;
COMMIT TRANSACTION;
