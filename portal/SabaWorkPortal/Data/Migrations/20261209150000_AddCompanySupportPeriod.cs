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
            defaultValueSql: "SYSUTCDATETIME()");

        migrationBuilder.AddColumn<DateTime>(
            name: "SupportEndsAtUtc",
            table: "Companies",
            type: "datetime2",
            nullable: false,
            defaultValueSql: "DATEADD(year, 1, SYSUTCDATETIME())");

    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(name: "SupportStartedAtUtc", table: "Companies");
        migrationBuilder.DropColumn(name: "SupportEndsAtUtc", table: "Companies");
    }
}
