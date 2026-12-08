using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261205180000_AddCrmCampaigns")]
public partial class AddCrmCampaigns : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'dbo.CrmCampaigns', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[CrmCampaigns] (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [CompanyId] int NOT NULL,
                    [TargetGroupId] int NOT NULL,
                    [Name] nvarchar(140) NOT NULL,
                    [Channel] int NOT NULL,
                    [Status] int NOT NULL,
                    [Subject] nvarchar(180) NOT NULL,
                    [Message] nvarchar(4000) NOT NULL,
                    [Objective] nvarchar(500) NOT NULL,
                    [Budget] decimal(18,2) NULL,
                    [CurrencyCode] nvarchar(3) NULL,
                    [ScheduledAtUtc] datetime2 NULL,
                    [CreatedByUserId] nvarchar(450) NOT NULL,
                    [CreatedAtUtc] datetime2 NOT NULL,
                    [UpdatedAtUtc] datetime2 NOT NULL,
                    CONSTRAINT [PK_CrmCampaigns] PRIMARY KEY ([Id])
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'AK_CrmCampaigns_CompanyId_Id' AND parent_object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
                ALTER TABLE [dbo].[CrmCampaigns] ADD CONSTRAINT [AK_CrmCampaigns_CompanyId_Id] UNIQUE ([CompanyId], [Id]);

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId' AND parent_object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
                ALTER TABLE [dbo].[CrmCampaigns] ADD CONSTRAINT [FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId]
                    FOREIGN KEY ([CompanyId], [TargetGroupId]) REFERENCES [dbo].[CrmTargetGroups] ([CompanyId], [Id]) ON DELETE NO ACTION;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc' AND object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
                CREATE INDEX [IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc] ON [dbo].[CrmCampaigns] ([CompanyId], [Status], [ScheduledAtUtc]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmCampaigns_CompanyId_TargetGroupId' AND object_id = OBJECT_ID(N'dbo.CrmCampaigns'))
                CREATE INDEX [IX_CrmCampaigns_CompanyId_TargetGroupId] ON [dbo].[CrmCampaigns] ([CompanyId], [TargetGroupId]);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Forward-only compatibility migration: preserve CRM data across historical migration lineages.
    }
}
