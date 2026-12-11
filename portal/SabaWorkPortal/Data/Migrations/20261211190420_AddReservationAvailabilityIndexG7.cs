using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddReservationAvailabilityIndexG7 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialReservations_CompanyId_InventoryLotId_WarehouseLocationId_Status",
                table: "ProductionMaterialReservations",
                columns: new[] { "CompanyId", "InventoryLotId", "WarehouseLocationId", "Status" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProductionMaterialReservations_CompanyId_InventoryLotId_WarehouseLocationId_Status",
                table: "ProductionMaterialReservations");
        }
    }
}
