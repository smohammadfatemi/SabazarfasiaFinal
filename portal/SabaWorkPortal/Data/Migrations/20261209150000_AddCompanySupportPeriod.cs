using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261209150000_AddCompanySupportPeriod")]
public sealed class AddCompanySupportPeriod : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "SupportStartedAtUtc",
            table: "Companies",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(2026, 12, 9, 0, 0, 0, DateTimeKind.Utc));

        migrationBuilder.AddColumn<DateTime>(
            name: "SupportEndsAtUtc",
            table: "Companies",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(2027, 12, 9, 0, 0, 0, DateTimeKind.Utc));

        migrationBuilder.Sql("UPDATE [Companies] SET [SupportStartedAtUtc] = SYSUTCDATETIME(), [SupportEndsAtUtc] = DATEADD(year, 1, SYSUTCDATETIME()) WHERE [SupportStartedAtUtc] = '2026-12-09T00:00:00' AND [SupportEndsAtUtc] = '2027-12-09T00:00:00';");
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "SupportStartedAtUtc", table: "Companies");
        migrationBuilder.DropColumn(name: "SupportEndsAtUtc", table: "Companies");
    }
}
