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
        migrationBuilder.CreateTable(
            name: "CrmCampaigns",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                TargetGroupId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(140)", maxLength: 140, nullable: false),
                Channel = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Subject = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                Message = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                Objective = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                Budget = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                ScheduledAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CrmCampaigns", x => x.Id);
                table.UniqueConstraint("AK_CrmCampaigns_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey(
                    name: "FK_CrmCampaigns_CrmTargetGroups_CompanyId_TargetGroupId",
                    columns: x => new { x.CompanyId, x.TargetGroupId },
                    principalTable: "CrmTargetGroups",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex("IX_CrmCampaigns_CompanyId_Status_ScheduledAtUtc",
            "CrmCampaigns", new[] { "CompanyId", "Status", "ScheduledAtUtc" });
        migrationBuilder.CreateIndex("IX_CrmCampaigns_CompanyId_TargetGroupId",
            "CrmCampaigns", new[] { "CompanyId", "TargetGroupId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "CrmCampaigns");
}
