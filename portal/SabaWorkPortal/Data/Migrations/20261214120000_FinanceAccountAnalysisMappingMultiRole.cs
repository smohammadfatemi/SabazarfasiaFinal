using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261214120000_FinanceAccountAnalysisMappingMultiRole")]
public sealed class FinanceAccountAnalysisMappingMultiRole : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_EffectiveFrom",
            table: "FinanceAccountAnalysisMappings");

        migrationBuilder.CreateIndex(
            name: "IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_Role_EffectiveFrom",
            table: "FinanceAccountAnalysisMappings",
            columns: new[] { "CompanyId", "AccountId", "Role", "EffectiveFrom" },
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_Role_EffectiveFrom",
            table: "FinanceAccountAnalysisMappings");

        migrationBuilder.CreateIndex(
            name: "IX_FinanceAccountAnalysisMappings_CompanyId_AccountId_EffectiveFrom",
            table: "FinanceAccountAnalysisMappings",
            columns: new[] { "CompanyId", "AccountId", "EffectiveFrom" },
            unique: true);
    }
}
