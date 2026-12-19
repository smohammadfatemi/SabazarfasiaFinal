using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkMaintenanceCostsToProductionOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "SourceMaintenanceDowntimeEventId",
                table: "ProductionCostEntries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "SourceMaintenanceLaborEntryId",
                table: "ProductionCostEntries",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "ProductionOrderId",
                table: "MaintenanceWorkOrders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_MaintenanceWorkOrderLaborEntries_CompanyId_Id",
                table: "MaintenanceWorkOrderLaborEntries",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_MaintenanceDowntimeEvents_CompanyId_Id",
                table: "MaintenanceDowntimeEvents",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostEntries_CompanyId_SourceMaintenanceDowntimeEventId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "SourceMaintenanceDowntimeEventId" },
                unique: true,
                filter: "[SourceMaintenanceDowntimeEventId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostEntries_CompanyId_SourceMaintenanceLaborEntryId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "SourceMaintenanceLaborEntryId" },
                unique: true,
                filter: "[SourceMaintenanceLaborEntryId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWorkOrders_CompanyId_ProductionOrderId_Status",
                table: "MaintenanceWorkOrders",
                columns: new[] { "CompanyId", "ProductionOrderId", "Status" });

            migrationBuilder.AddForeignKey(
                name: "FK_MaintenanceWorkOrders_ProductionOrders_CompanyId_ProductionOrderId",
                table: "MaintenanceWorkOrders",
                columns: new[] { "CompanyId", "ProductionOrderId" },
                principalTable: "ProductionOrders",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCostEntries_MaintenanceDowntimeEvents_CompanyId_SourceMaintenanceDowntimeEventId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "SourceMaintenanceDowntimeEventId" },
                principalTable: "MaintenanceDowntimeEvents",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionCostEntries_MaintenanceWorkOrderLaborEntries_CompanyId_SourceMaintenanceLaborEntryId",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "SourceMaintenanceLaborEntryId" },
                principalTable: "MaintenanceWorkOrderLaborEntries",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_MaintenanceWorkOrders_ProductionOrders_CompanyId_ProductionOrderId",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCostEntries_MaintenanceDowntimeEvents_CompanyId_SourceMaintenanceDowntimeEventId",
                table: "ProductionCostEntries");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionCostEntries_MaintenanceWorkOrderLaborEntries_CompanyId_SourceMaintenanceLaborEntryId",
                table: "ProductionCostEntries");

            migrationBuilder.DropIndex(
                name: "IX_ProductionCostEntries_CompanyId_SourceMaintenanceDowntimeEventId",
                table: "ProductionCostEntries");

            migrationBuilder.DropIndex(
                name: "IX_ProductionCostEntries_CompanyId_SourceMaintenanceLaborEntryId",
                table: "ProductionCostEntries");

            migrationBuilder.DropIndex(
                name: "IX_MaintenanceWorkOrders_CompanyId_ProductionOrderId_Status",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_MaintenanceWorkOrderLaborEntries_CompanyId_Id",
                table: "MaintenanceWorkOrderLaborEntries");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_MaintenanceDowntimeEvents_CompanyId_Id",
                table: "MaintenanceDowntimeEvents");

            migrationBuilder.DropColumn(
                name: "SourceMaintenanceDowntimeEventId",
                table: "ProductionCostEntries");

            migrationBuilder.DropColumn(
                name: "SourceMaintenanceLaborEntryId",
                table: "ProductionCostEntries");

            migrationBuilder.DropColumn(
                name: "ProductionOrderId",
                table: "MaintenanceWorkOrders");
        }
    }
}
