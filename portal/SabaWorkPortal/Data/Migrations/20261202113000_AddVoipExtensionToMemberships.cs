using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261202113000_AddVoipExtensionToMemberships")]
public partial class AddVoipExtensionToMemberships : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "VoipExtension",
            table: "CompanyMemberships",
            type: "nvarchar(32)",
            maxLength: 32,
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "IX_CompanyMemberships_CompanyId_VoipExtension",
            table: "CompanyMemberships",
            columns: new[] { "CompanyId", "VoipExtension" },
            unique: true,
            filter: "[VoipExtension] IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_CompanyMemberships_CompanyId_VoipExtension",
            table: "CompanyMemberships");

        migrationBuilder.DropColumn(
            name: "VoipExtension",
            table: "CompanyMemberships");
    }
}
