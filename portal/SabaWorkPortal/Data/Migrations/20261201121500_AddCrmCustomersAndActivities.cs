using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261201121500_AddCrmCustomersAndActivities")]
public partial class AddCrmCustomersAndActivities : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CrmCustomers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Organization = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Phone = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Email = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OwnerUserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                NextFollowUpAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Notes = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CrmCustomers", x => x.Id);
                table.UniqueConstraint("AK_CrmCustomers_CompanyId_Id", x => new { x.CompanyId, x.Id });
            });

        migrationBuilder.CreateTable(
            name: "CrmActivities",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ActivityType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Summary = table.Column<string>(type: "nvarchar(max)", nullable: false),
                OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                NextFollowUpAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CrmActivities", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_CrmCustomers_CompanyId_Name",
            table: "CrmCustomers",
            columns: new[] { "CompanyId", "Name" });

        migrationBuilder.CreateIndex(
            name: "IX_CrmCustomers_CompanyId_NextFollowUpAt",
            table: "CrmCustomers",
            columns: new[] { "CompanyId", "NextFollowUpAt" });

        migrationBuilder.CreateIndex(
            name: "IX_CrmActivities_CompanyId_CustomerId_OccurredAt",
            table: "CrmActivities",
            columns: new[] { "CompanyId", "CustomerId", "OccurredAt" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "CrmActivities");
        migrationBuilder.DropTable(name: "CrmCustomers");
    }
}
