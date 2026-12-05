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
        migrationBuilder.CreateTable(
            name: "CrmOpportunities",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Description = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                ProbabilityPercent = table.Column<int>(type: "int", nullable: false),
                Stage = table.Column<int>(type: "int", nullable: false),
                ExpectedCloseAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Source = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Competitor = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                LossReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CrmOpportunities", x => x.Id);
                table.UniqueConstraint("AK_CrmOpportunities_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey(
                    name: "FK_CrmOpportunities_CrmCustomers_CompanyId_CustomerId",
                    columns: x => new { x.CompanyId, x.CustomerId },
                    principalTable: "CrmCustomers",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_CrmOpportunities_CompanyId_Stage_ExpectedCloseAtUtc",
            "CrmOpportunities", new[] { "CompanyId", "Stage", "ExpectedCloseAtUtc" });
        migrationBuilder.CreateIndex("IX_CrmOpportunities_CompanyId_CustomerId_CreatedAtUtc",
            "CrmOpportunities", new[] { "CompanyId", "CustomerId", "CreatedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "CrmOpportunities");
}
