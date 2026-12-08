using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

/// <summary>
/// Aligns EF metadata with the composite company-scoped foreign keys already present in production.
/// The production schema already has these constraints; this migration intentionally performs no DDL.
/// </summary>
public partial class AlignQuotationTenantForeignKeys : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        // Intentionally empty: composite company foreign keys are already installed and verified.
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        // Intentionally empty: never remove tenant-bound constraints or quotation data on rollback.
    }
}