using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261214140000_ArchiveActivityLogs")]
public partial class ArchiveActivityLogs : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateIndex(
            name: "IX_ActivityLogs_CompanyId_OccurredAt",
            table: "ActivityLogs",
            columns: new[] { "CompanyId", "OccurredAt" });

        migrationBuilder.CreateTable(
            name: "ActivityLogArchives",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                OriginalActivityLogId = table.Column<long>(type: "bigint", nullable: false),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                ActionKey = table.Column<string>(type: "nvarchar(max)", nullable: false),
                PreviousValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                NewValue = table.Column<string>(type: "nvarchar(max)", nullable: true),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                EntityType = table.Column<string>(type: "nvarchar(max)", nullable: true),
                EntityId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                OccurredAt = table.Column<DateTime>(type: "datetime2", nullable: false),
                ArchivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ActivityLogArchives", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityLogArchives_CompanyId_OccurredAt",
            table: "ActivityLogArchives",
            columns: new[] { "CompanyId", "OccurredAt" });

        migrationBuilder.CreateIndex(
            name: "IX_ActivityLogArchives_OriginalActivityLogId",
            table: "ActivityLogArchives",
            column: "OriginalActivityLogId",
            unique: true);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ActivityLogArchives");
        migrationBuilder.DropIndex(
            name: "IX_ActivityLogs_CompanyId_OccurredAt",
            table: "ActivityLogs");
    }
}
