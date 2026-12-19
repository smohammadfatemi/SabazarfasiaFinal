using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261202130000_RepairCrmMigrationOrder")]
public partial class RepairCrmMigrationOrder : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') IS NOT NULL
   AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') <> 900
BEGIN
    IF EXISTS (SELECT 1 FROM [dbo].[CrmCustomers] WHERE LEN([Name]) > 450)
        THROW 51000, 'CrmCustomers.Name contains values longer than 450 characters; clean the data before applying this migration.', 1;

    ALTER TABLE [dbo].[CrmCustomers] ALTER COLUMN [Name] nvarchar(450) NOT NULL;
END;

IF OBJECT_ID(N'dbo.VoipCalls', N'U') IS NOT NULL
   AND OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
   AND NOT EXISTS (
       SELECT 1
       FROM sys.foreign_keys
       WHERE name = N'FK_VoipCalls_CrmCustomers_CompanyId_CustomerId'
         AND parent_object_id = OBJECT_ID(N'dbo.VoipCalls'))
BEGIN
    ALTER TABLE [dbo].[VoipCalls] WITH CHECK
        ADD CONSTRAINT [FK_VoipCalls_CrmCustomers_CompanyId_CustomerId]
        FOREIGN KEY ([CompanyId], [CustomerId])
        REFERENCES [dbo].[CrmCustomers] ([CompanyId], [Id])
        ON DELETE NO ACTION;

    ALTER TABLE [dbo].[VoipCalls]
        CHECK CONSTRAINT [FK_VoipCalls_CrmCustomers_CompanyId_CustomerId];
END;
");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.VoipCalls', N'U') IS NOT NULL
   AND EXISTS (
       SELECT 1
       FROM sys.foreign_keys
       WHERE name = N'FK_VoipCalls_CrmCustomers_CompanyId_CustomerId'
         AND parent_object_id = OBJECT_ID(N'dbo.VoipCalls'))
BEGIN
    ALTER TABLE [dbo].[VoipCalls]
        DROP CONSTRAINT [FK_VoipCalls_CrmCustomers_CompanyId_CustomerId];
END;

IF OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') IS NOT NULL
   AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') <> -1
BEGIN
    ALTER TABLE [dbo].[CrmCustomers] ALTER COLUMN [Name] nvarchar(max) NOT NULL;
END;
");
    }
}
