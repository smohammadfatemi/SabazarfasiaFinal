SET XACT_ABORT ON;
BEGIN TRANSACTION;

IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261206120451_AddCrmOpportunitiesCampaignsAndNotes')
    THROW 51000, 'Expected consolidated CRM migration is not recorded; migration history was not changed.', 1;

-- Verify the already-existing schema before marking the split migration IDs as applied.
IF OBJECT_ID(N'dbo.CrmOpportunities', N'U') IS NULL
    THROW 51000, 'CrmOpportunities table is missing.', 1;
IF COL_LENGTH(N'dbo.CrmOpportunities', N'Title') <> 320
   OR COL_LENGTH(N'dbo.CrmOpportunities', N'Description') <> 8000
   OR COL_LENGTH(N'dbo.CrmOpportunities', N'OwnerUserId') <> 900
   OR COL_LENGTH(N'dbo.CrmOpportunities', N'CurrencyCode') <> 6
    THROW 51000, 'CrmOpportunities columns do not match the split migration.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CrmOpportunities') AND name = N'AK_CrmOpportunities_CompanyId_Id' AND is_unique = 1)
    THROW 51000, 'CrmOpportunities tenant alternate key is missing.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.CrmOpportunities') AND name = N'FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId')
    THROW 51000, 'CrmOpportunities customer tenant foreign key is missing.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CrmOpportunities') AND name = N'IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CrmOpportunities') AND name = N'IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc')
    THROW 51000, 'CrmOpportunities expected indexes are missing.', 1;

IF OBJECT_ID(N'dbo.CrmCampaigns', N'U') IS NULL
    THROW 51000, 'CrmCampaigns table is missing.', 1;
IF COL_LENGTH(N'dbo.CrmCampaigns', N'Name') <> 280
   OR COL_LENGTH(N'dbo.CrmCampaigns', N'Subject') <> 360
   OR COL_LENGTH(N'dbo.CrmCampaigns', N'Message') <> 8000
   OR COL_LENGTH(N'dbo.CrmCampaigns', N'CreatedByUserId') <> 900
    THROW 51000, 'CrmCampaigns columns do not match the split migration.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CrmCampaigns') AND name = N'AK_CrmCampaigns_CompanyId_Id' AND is_unique = 1)
    THROW 51000, 'CrmCampaigns tenant alternate key is missing.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE parent_object_id = OBJECT_ID(N'dbo.CrmCampaigns') AND name = N'FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId')
    THROW 51000, 'CrmCampaigns target-group tenant foreign key is missing.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CrmCampaigns') AND name = N'IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc')
   OR NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.CrmCampaigns') AND name = N'IX_CrmCampaigns_CompanyId_TargetGroupId')
    THROW 51000, 'CrmCampaigns expected indexes are missing.', 1;

IF OBJECT_ID(N'dbo.Notes', N'U') IS NULL
    THROW 51000, 'Notes table is missing.', 1;
IF COL_LENGTH(N'dbo.Notes', N'UserId') <> 900
   OR COL_LENGTH(N'dbo.Notes', N'Title') <> 320
   OR COL_LENGTH(N'dbo.Notes', N'Body') <> 8000
    THROW 51000, 'Notes columns do not match the split migration.', 1;
IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Notes') AND name = N'IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc')
    THROW 51000, 'Notes expected index is missing.', 1;

IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261205160000_AddCrmOpportunities')
    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES (N'20261205160000_AddCrmOpportunities', N'10.0.15');
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261205180000_AddCrmCampaigns')
    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES (N'20261205180000_AddCrmCampaigns', N'10.0.15');
IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261205190000_AddPortalNotes')
    INSERT INTO dbo.__EFMigrationsHistory (MigrationId, ProductVersion)
    VALUES (N'20261205190000_AddPortalNotes', N'10.0.15');

COMMIT TRANSACTION;
