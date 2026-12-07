using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

/// <summary>
/// Synchronizes the EF model snapshot with tenant-scoped quotation and service-desk entities.
/// Their schema is already created by the historical migrations 20261206125119,
/// 20261206132509 and 20261207061830. This migration intentionally performs no DDL.
/// </summary>
public partial class AlignQuotationAndServiceDeskSnapshot : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Intentionally empty: existing tables and constraints are covered by prior migrations.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally empty: reverting a model snapshot must never drop production data.
    }
}