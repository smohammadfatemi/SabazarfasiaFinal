using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkMaintenanceAssetsToProductionWorkCenters : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "MaintenanceAssetId",
                table: "ProductionWorkCenters",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OperationalStatus",
                table: "MaintenanceAssets",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionWorkCenters_CompanyId_MaintenanceAssetId",
                table: "ProductionWorkCenters",
                columns: new[] { "CompanyId", "MaintenanceAssetId" });

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionWorkCenters_MaintenanceAssets_CompanyId_MaintenanceAssetId",
                table: "ProductionWorkCenters",
                columns: new[] { "CompanyId", "MaintenanceAssetId" },
                principalTable: "MaintenanceAssets",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionWorkCenters_MaintenanceAssets_CompanyId_MaintenanceAssetId",
                table: "ProductionWorkCenters");

            migrationBuilder.DropIndex(
                name: "IX_ProductionWorkCenters_CompanyId_MaintenanceAssetId",
                table: "ProductionWorkCenters");

            migrationBuilder.DropColumn(
                name: "MaintenanceAssetId",
                table: "ProductionWorkCenters");

            migrationBuilder.DropColumn(
                name: "OperationalStatus",
                table: "MaintenanceAssets");
        }
    }
}
