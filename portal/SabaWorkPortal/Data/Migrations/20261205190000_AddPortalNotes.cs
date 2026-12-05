using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261205190000_AddPortalNotes")]
public partial class AddPortalNotes : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Notes",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Body = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                ReminderAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsCompleted = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_Notes", x => x.Id));

        migrationBuilder.CreateIndex(
            name: "IX_Notes_CompanyId_UserId_IsCompleted_ReminderAtUtc",
            table: "Notes",
            columns: new[] { "CompanyId", "UserId", "IsCompleted", "ReminderAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "Notes");
}
