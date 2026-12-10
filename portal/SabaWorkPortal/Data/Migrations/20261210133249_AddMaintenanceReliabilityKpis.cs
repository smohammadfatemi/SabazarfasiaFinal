using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceReliabilityKpis : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CorrectiveAction",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FailureMechanism",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FailureMode",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ImmediateAction",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsRepeatFailure",
                table: "MaintenanceWorkOrders",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "OperatingCounterUnit",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OperatingHoursAtFailure",
                table: "MaintenanceWorkOrders",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreventiveAction",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ProductionImpactMinutes",
                table: "MaintenanceWorkOrders",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "RootCauseAnalysis",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(3000)",
                maxLength: 3000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RootCauseCategory",
                table: "MaintenanceWorkOrders",
                type: "nvarchar(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_MaintenanceWorkOrders_CompanyId_Id",
                table: "MaintenanceWorkOrders",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.AddUniqueConstraint(
                name: "AK_InventoryMovements_CompanyId_Id",
                table: "InventoryMovements",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateTable(
                name: "MaintenanceKpiDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Formula = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    CalculationBoundary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DataSource = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Frequency = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TargetValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    WarningThreshold = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    IsApproved = table.Column<bool>(type: "bit", nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceKpiDefinitions", x => x.Id);
                    table.UniqueConstraint("AK_MaintenanceKpiDefinitions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceWorkOrderParts",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    WorkOrderId = table.Column<long>(type: "bigint", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    InventoryLotId = table.Column<long>(type: "bigint", nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "int", nullable: false),
                    InventoryMovementId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCostSnapshot = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    IssuedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceWorkOrderParts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MaintenanceWorkOrderParts_InventoryItems_CompanyId_InventoryItemId",
                        columns: x => new { x.CompanyId, x.InventoryItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceWorkOrderParts_InventoryLots_CompanyId_InventoryItemId_InventoryLotId",
                        columns: x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceWorkOrderParts_InventoryMovements_CompanyId_InventoryMovementId",
                        columns: x => new { x.CompanyId, x.InventoryMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceWorkOrderParts_MaintenanceWorkOrders_CompanyId_WorkOrderId",
                        columns: x => new { x.CompanyId, x.WorkOrderId },
                        principalTable: "MaintenanceWorkOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceWorkOrderParts_WarehouseLocations_CompanyId_WarehouseLocationId",
                        columns: x => new { x.CompanyId, x.WarehouseLocationId },
                        principalTable: "WarehouseLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceKpiDefinitions_CompanyId_Code",
                table: "MaintenanceKpiDefinitions",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceKpiDefinitions_CompanyId_IsActive_IsApproved",
                table: "MaintenanceKpiDefinitions",
                columns: new[] { "CompanyId", "IsActive", "IsApproved" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWorkOrderParts_CompanyId_InventoryItemId_InventoryLotId",
                table: "MaintenanceWorkOrderParts",
                columns: new[] { "CompanyId", "InventoryItemId", "InventoryLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWorkOrderParts_CompanyId_InventoryMovementId",
                table: "MaintenanceWorkOrderParts",
                columns: new[] { "CompanyId", "InventoryMovementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWorkOrderParts_CompanyId_WarehouseLocationId",
                table: "MaintenanceWorkOrderParts",
                columns: new[] { "CompanyId", "WarehouseLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceWorkOrderParts_CompanyId_WorkOrderId_IssuedAtUtc",
                table: "MaintenanceWorkOrderParts",
                columns: new[] { "CompanyId", "WorkOrderId", "IssuedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenanceKpiDefinitions");

            migrationBuilder.DropTable(
                name: "MaintenanceWorkOrderParts");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_MaintenanceWorkOrders_CompanyId_Id",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_InventoryMovements_CompanyId_Id",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "CorrectiveAction",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "FailureMechanism",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "FailureMode",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "ImmediateAction",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "IsRepeatFailure",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "OperatingCounterUnit",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "OperatingHoursAtFailure",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "PreventiveAction",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "ProductionImpactMinutes",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "RootCauseAnalysis",
                table: "MaintenanceWorkOrders");

            migrationBuilder.DropColumn(
                name: "RootCauseCategory",
                table: "MaintenanceWorkOrders");
        }
    }
}
