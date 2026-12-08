using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261205160000_AddCrmOpportunities")]
public partial class AddCrmOpportunities : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'dbo.CrmOpportunities', N'U') IS NULL
            BEGIN
                CREATE TABLE [dbo].[CrmOpportunities] (
                    [Id] int IDENTITY(1,1) NOT NULL,
                    [CompanyId] int NOT NULL,
                    [CustomerId] int NOT NULL,
                    [Title] nvarchar(160) NOT NULL,
                    [Description] nvarchar(4000) NOT NULL,
                    [Amount] decimal(18,2) NULL,
                    [CurrencyCode] nvarchar(3) NULL,
                    [ProbabilityPercent] int NOT NULL,
                    [Stage] int NOT NULL,
                    [ExpectedCloseAtUtc] datetime2 NULL,
                    [OwnerUserId] nvarchar(450) NOT NULL,
                    [Source] nvarchar(100) NOT NULL,
                    [Competitor] nvarchar(160) NOT NULL,
                    [LossReason] nvarchar(500) NOT NULL,
                    [CreatedAtUtc] datetime2 NOT NULL,
                    [UpdatedAtUtc] datetime2 NOT NULL,
                    CONSTRAINT [PK_CrmOpportunities] PRIMARY KEY ([Id])
                );
            END;

            IF NOT EXISTS (SELECT 1 FROM sys.key_constraints WHERE name = N'AK_CrmOpportunities_CompanyId_Id' AND parent_object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
                ALTER TABLE [dbo].[CrmOpportunities] ADD CONSTRAINT [AK_CrmOpportunities_CompanyId_Id] UNIQUE ([CompanyId], [Id]);

            IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE name = N'FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId' AND parent_object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
                ALTER TABLE [dbo].[CrmOpportunities] ADD CONSTRAINT [FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId]
                    FOREIGN KEY ([CompanyId], [CustomerId]) REFERENCES [dbo].[CrmCustomers] ([CompanyId], [Id]) ON DELETE NO ACTION;

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc' AND object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
                CREATE INDEX [IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc] ON [dbo].[CrmOpportunities] ([CompanyId], [Stage], [ExpectedCloseAtUtc]);

            IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = N'IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc' AND object_id = OBJECT_ID(N'dbo.CrmOpportunities'))
                CREATE INDEX [IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc] ON [dbo].[CrmOpportunities] ([CompanyId], [CustomerId], [CreatedAtUtc]);
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Forward-only compatibility migration: preserve CRM data across historical migration lineages.
    }
}
