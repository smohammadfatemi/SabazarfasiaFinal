using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddWarehouseStockThresholds : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "MaximumStockLevel",
                table: "InventoryItems",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MinimumStockLevel",
                table: "InventoryItems",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventoryItems_MaximumStockLevel_NonNegative",
                table: "InventoryItems",
                sql: "[MaximumStockLevel] IS NULL OR [MaximumStockLevel] >= (0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventoryItems_MinimumStockLevel_NonNegative",
                table: "InventoryItems",
                sql: "[MinimumStockLevel] IS NULL OR [MinimumStockLevel] >= (0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_InventoryItems_StockRange_Valid",
                table: "InventoryItems",
                sql: "[MinimumStockLevel] IS NULL OR [MaximumStockLevel] IS NULL OR [MaximumStockLevel] >= [MinimumStockLevel]");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_InventoryItems_MaximumStockLevel_NonNegative",
                table: "InventoryItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InventoryItems_MinimumStockLevel_NonNegative",
                table: "InventoryItems");

            migrationBuilder.DropCheckConstraint(
                name: "CK_InventoryItems_StockRange_Valid",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "MaximumStockLevel",
                table: "InventoryItems");

            migrationBuilder.DropColumn(
                name: "MinimumStockLevel",
                table: "InventoryItems");
        }
    }
}
