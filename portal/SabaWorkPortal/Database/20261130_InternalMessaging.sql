/* DEPRECATED for current installs: DirectMessages and MessageAttachments are already included in InitialPortal.sql under the current EF model table names. Do not run this patch on a fresh database created by the current EF migration. Historical reference only. */
/* Tenant-safe private chat schema. Backup DB before applying. */
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID('dbo.PortalDirectMessages','U') IS NULL
BEGIN
 CREATE TABLE dbo.PortalDirectMessages(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalDirectMessages PRIMARY KEY,
  CompanyId int NOT NULL,
  SenderId nvarchar(450) NOT NULL,
  RecipientId nvarchar(450) NOT NULL,
  Body nvarchar(max) NOT NULL,
  SentAt datetime2 NOT NULL,
  ReadAt datetime2 NULL,
  CONSTRAINT AK_PortalDirectMessages_CompanyId_Id UNIQUE(CompanyId,Id)
 );
 CREATE INDEX IX_PortalDirectMessages_Company_Sender_Recipient_Sent
  ON dbo.PortalDirectMessages(CompanyId,SenderId,RecipientId,SentAt);
 CREATE INDEX IX_PortalDirectMessages_Recipient_ReadAt
  ON dbo.PortalDirectMessages(RecipientId,ReadAt);
END;
IF OBJECT_ID('dbo.PortalMessageAttachments','U') IS NULL
BEGIN
 CREATE TABLE dbo.PortalMessageAttachments(
  Id int IDENTITY(1,1) NOT NULL CONSTRAINT PK_PortalMessageAttachments PRIMARY KEY,
  CompanyId int NOT NULL,
  MessageId int NOT NULL,
  StoredName nvarchar(max) NOT NULL,
  OriginalName nvarchar(max) NOT NULL,
  ContentType nvarchar(max) NOT NULL,
  SizeBytes bigint NOT NULL,
  CONSTRAINT FK_PortalMessageAttachments_Messages_CompanyId_MessageId
   FOREIGN KEY(CompanyId,MessageId) REFERENCES dbo.PortalDirectMessages(CompanyId,Id) ON DELETE CASCADE
 );
 CREATE INDEX IX_PortalMessageAttachments_Company_Message
  ON dbo.PortalMessageAttachments(CompanyId,MessageId);
END;
COMMIT TRANSACTION;
