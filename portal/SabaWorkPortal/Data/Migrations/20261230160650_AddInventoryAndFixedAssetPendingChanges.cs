using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <summary>
    /// Compatibility marker for schema changes that are already applied by the
    /// earlier inventory and fixed-asset migrations.
    ///
    /// The production and isolated SQL Server schemas were reconciled against
    /// the model before this migration was recorded. Replaying the generated
    /// DDL on a clean database duplicated columns, tables, indexes and
    /// constraints created by earlier migrations (for example,
    /// InventoryItems.MaximumStockLevel). Keep this migration in history as a
    /// no-op so fresh installs and existing databases follow the same chain.
    /// </summary>
    public partial class AddInventoryAndFixedAssetPendingChanges : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: all represented objects are created by
            // earlier migrations in this migration chain.
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Intentionally empty: this migration owns no schema objects.
        }
    }
}
