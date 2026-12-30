using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class HardenWarehouseStocktakeConcurrency : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_InventoryCounts_CompanyId_WarehouseLocationId",
                table: "InventoryCounts");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryCounts_CompanyId_WarehouseLocationId",
                table: "InventoryCounts",
                columns: new[] { "CompanyId", "WarehouseLocationId" },
                unique: true,
                filter: "[Status] = 1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_InventoryCounts_CompanyId_WarehouseLocationId",
                table: "InventoryCounts");

            migrationBuilder.CreateIndex(
                name: "IX_InventoryCounts_CompanyId_WarehouseLocationId",
                table: "InventoryCounts",
                columns: new[] { "CompanyId", "WarehouseLocationId" });
        }
    }
}
