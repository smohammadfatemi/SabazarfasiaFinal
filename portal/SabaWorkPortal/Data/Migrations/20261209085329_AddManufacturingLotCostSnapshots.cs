using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManufacturingLotCostSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "ProductionMaterialIssues",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "IRR");

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "InventoryLots",
                type: "nvarchar(3)",
                maxLength: 3,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<decimal>(
                name: "UnitCost",
                table: "InventoryLots",
                type: "decimal(18,6)",
                nullable: false,
                defaultValue: 0m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "ProductionMaterialIssues");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "InventoryLots");

            migrationBuilder.DropColumn(
                name: "UnitCost",
                table: "InventoryLots");
        }
    }
}
