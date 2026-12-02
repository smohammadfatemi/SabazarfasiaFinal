using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignCrmModelSnapshot : Migration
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
");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF OBJECT_ID(N'dbo.CrmCustomers', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') IS NOT NULL
   AND COL_LENGTH(N'dbo.CrmCustomers', N'Name') <> -1
BEGIN
    ALTER TABLE [dbo].[CrmCustomers] ALTER COLUMN [Name] nvarchar(max) NOT NULL;
END;
");
        }
    }
}
