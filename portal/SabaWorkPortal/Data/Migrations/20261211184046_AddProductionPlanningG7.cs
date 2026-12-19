using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductionPlanningG7 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<long>(
                name: "PlanningLineId",
                table: "ProductionOrders",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "PlanningRunId",
                table: "ProductionOrders",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ProductionDemands",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    DemandNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    ProductItemId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    Source = table.Column<int>(type: "int", nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionDemands", x => x.Id);
                    table.UniqueConstraint("AK_ProductionDemands_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProductionDemands_Quantities", "[Quantity] > (0) AND [PlannedQuantity] >= (0) AND [PlannedQuantity] <= [Quantity] AND [Priority] BETWEEN 1 AND 5");
                    table.ForeignKey(
                        name: "FK_ProductionDemands_InventoryItems_CompanyId_ProductItemId",
                        columns: x => new { x.CompanyId, x.ProductItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionMaterialReservations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    ComponentItemId = table.Column<int>(type: "int", nullable: false),
                    InventoryLotId = table.Column<long>(type: "bigint", nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReservedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReleasedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConsumedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionMaterialReservations", x => x.Id);
                    table.UniqueConstraint("AK_ProductionMaterialReservations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProductionMaterialReservations_Quantity_Positive", "[Quantity] > (0)");
                    table.ForeignKey(
                        name: "FK_ProductionMaterialReservations_InventoryItems_CompanyId_ComponentItemId",
                        columns: x => new { x.CompanyId, x.ComponentItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialReservations_InventoryLots_CompanyId_ComponentItemId_InventoryLotId",
                        columns: x => new { x.CompanyId, x.ComponentItemId, x.InventoryLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialReservations_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialReservations_WarehouseLocations_CompanyId_WarehouseLocationId",
                        columns: x => new { x.CompanyId, x.WarehouseLocationId },
                        principalTable: "WarehouseLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionPlanningCalendarDays",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsWorkingDay = table.Column<bool>(type: "bit", nullable: false),
                    AvailableMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ShiftPattern = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionPlanningCalendarDays", x => x.Id);
                    table.CheckConstraint("CK_ProductionPlanningCalendarDays_Minutes", "[AvailableMinutes] >= (0) AND ([IsWorkingDay] = 1 OR [AvailableMinutes] = 0)");
                });

            migrationBuilder.CreateTable(
                name: "ProductionPlanningRuns",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RunNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    HorizonStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    HorizonEndUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    DemandCount = table.Column<int>(type: "int", nullable: false),
                    TotalDemandQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    MaterialShortageQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CapacityOverloadMinutes = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    UnscheduledOperationCount = table.Column<int>(type: "int", nullable: false),
                    MissingRoutingCount = table.Column<int>(type: "int", nullable: false),
                    CalculationNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CalculatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionPlanningRuns", x => x.Id);
                    table.UniqueConstraint("AK_ProductionPlanningRuns_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProductionPlanningRuns_Horizon", "[HorizonEndUtc] > [HorizonStartUtc]");
                });

            migrationBuilder.CreateTable(
                name: "ProductionWorkCenters",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Location = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    MinutesPerShift = table.Column<decimal>(type: "decimal(8,2)", precision: 8, scale: 2, nullable: false),
                    ShiftsPerDay = table.Column<int>(type: "int", nullable: false),
                    WorkingDaysPerWeek = table.Column<int>(type: "int", nullable: false),
                    IsBottleneck = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionWorkCenters", x => x.Id);
                    table.UniqueConstraint("AK_ProductionWorkCenters_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProductionWorkCenters_Capacity", "[MinutesPerShift] > (0) AND [ShiftsPerDay] BETWEEN 1 AND 4 AND [WorkingDaysPerWeek] BETWEEN 1 AND 7");
                });

            migrationBuilder.CreateTable(
                name: "ProductionPlanningLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    PlanningRunId = table.Column<long>(type: "bigint", nullable: false),
                    DemandId = table.Column<long>(type: "bigint", nullable: false),
                    ProductItemId = table.Column<int>(type: "int", nullable: false),
                    BomId = table.Column<int>(type: "int", nullable: false),
                    DemandQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    AvailableFinishedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnplannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PlannedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PlannedFinishUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionPlanningLines", x => x.Id);
                    table.UniqueConstraint("AK_ProductionPlanningLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductionPlanningLines_InventoryItems_CompanyId_ProductItemId",
                        columns: x => new { x.CompanyId, x.ProductItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionPlanningLines_ProductionDemands_CompanyId_DemandId",
                        columns: x => new { x.CompanyId, x.DemandId },
                        principalTable: "ProductionDemands",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionPlanningLines_ProductionPlanningRuns_CompanyId_PlanningRunId",
                        columns: x => new { x.CompanyId, x.PlanningRunId },
                        principalTable: "ProductionPlanningRuns",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductionRoutingOperations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductItemId = table.Column<int>(type: "int", nullable: false),
                    WorkCenterId = table.Column<int>(type: "int", nullable: false),
                    OperationCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OperationName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    SetupMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    RunMinutesPerUnit = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EffectiveToUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionRoutingOperations", x => x.Id);
                    table.CheckConstraint("CK_ProductionRoutingOperations_Times", "[SetupMinutes] >= (0) AND [RunMinutesPerUnit] > (0)");
                    table.ForeignKey(
                        name: "FK_ProductionRoutingOperations_InventoryItems_CompanyId_ProductItemId",
                        columns: x => new { x.CompanyId, x.ProductItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionRoutingOperations_ProductionWorkCenters_CompanyId_WorkCenterId",
                        columns: x => new { x.CompanyId, x.WorkCenterId },
                        principalTable: "ProductionWorkCenters",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionCapacityLoads",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    PlanningRunId = table.Column<long>(type: "bigint", nullable: false),
                    PlanningLineId = table.Column<long>(type: "bigint", nullable: false),
                    WorkCenterId = table.Column<int>(type: "int", nullable: false),
                    WorkDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RequiredMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    AvailableMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    OverloadMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCapacityLoads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionCapacityLoads_ProductionPlanningLines_CompanyId_PlanningLineId",
                        columns: x => new { x.CompanyId, x.PlanningLineId },
                        principalTable: "ProductionPlanningLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductionCapacityLoads_ProductionPlanningRuns_CompanyId_PlanningRunId",
                        columns: x => new { x.CompanyId, x.PlanningRunId },
                        principalTable: "ProductionPlanningRuns",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionCapacityLoads_ProductionWorkCenters_CompanyId_WorkCenterId",
                        columns: x => new { x.CompanyId, x.WorkCenterId },
                        principalTable: "ProductionWorkCenters",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionMaterialRequirements",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    PlanningRunId = table.Column<long>(type: "bigint", nullable: false),
                    PlanningLineId = table.Column<long>(type: "bigint", nullable: false),
                    ParentProductItemId = table.Column<int>(type: "int", nullable: false),
                    ComponentItemId = table.Column<int>(type: "int", nullable: false),
                    BomId = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    GrossRequirement = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    AvailableQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    NetRequirement = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapAllowanceQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    RequiredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionMaterialRequirements", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialRequirements_InventoryItems_CompanyId_ComponentItemId",
                        columns: x => new { x.CompanyId, x.ComponentItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialRequirements_ProductionPlanningLines_CompanyId_PlanningLineId",
                        columns: x => new { x.CompanyId, x.PlanningLineId },
                        principalTable: "ProductionPlanningLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialRequirements_ProductionPlanningRuns_CompanyId_PlanningRunId",
                        columns: x => new { x.CompanyId, x.PlanningRunId },
                        principalTable: "ProductionPlanningRuns",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_PlanningLineId",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "PlanningLineId" },
                unique: true,
                filter: "[PlanningLineId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_PlanningRunId",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "PlanningRunId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCapacityLoads_CompanyId_PlanningLineId",
                table: "ProductionCapacityLoads",
                columns: new[] { "CompanyId", "PlanningLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCapacityLoads_CompanyId_PlanningRunId_PlanningLineId_WorkCenterId_WorkDateUtc",
                table: "ProductionCapacityLoads",
                columns: new[] { "CompanyId", "PlanningRunId", "PlanningLineId", "WorkCenterId", "WorkDateUtc" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCapacityLoads_CompanyId_WorkCenterId",
                table: "ProductionCapacityLoads",
                columns: new[] { "CompanyId", "WorkCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionDemands_CompanyId_DemandNumber",
                table: "ProductionDemands",
                columns: new[] { "CompanyId", "DemandNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionDemands_CompanyId_ProductItemId",
                table: "ProductionDemands",
                columns: new[] { "CompanyId", "ProductItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionDemands_CompanyId_Status_DueAtUtc_Priority",
                table: "ProductionDemands",
                columns: new[] { "CompanyId", "Status", "DueAtUtc", "Priority" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialRequirements_CompanyId_ComponentItemId",
                table: "ProductionMaterialRequirements",
                columns: new[] { "CompanyId", "ComponentItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialRequirements_CompanyId_PlanningLineId",
                table: "ProductionMaterialRequirements",
                columns: new[] { "CompanyId", "PlanningLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialRequirements_CompanyId_PlanningRunId_ComponentItemId_RequiredAtUtc",
                table: "ProductionMaterialRequirements",
                columns: new[] { "CompanyId", "PlanningRunId", "ComponentItemId", "RequiredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialReservations_CompanyId_ComponentItemId_InventoryLotId_WarehouseLocationId_Status",
                table: "ProductionMaterialReservations",
                columns: new[] { "CompanyId", "ComponentItemId", "InventoryLotId", "WarehouseLocationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialReservations_CompanyId_ProductionOrderId_ComponentItemId_InventoryLotId_WarehouseLocationId",
                table: "ProductionMaterialReservations",
                columns: new[] { "CompanyId", "ProductionOrderId", "ComponentItemId", "InventoryLotId", "WarehouseLocationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialReservations_CompanyId_WarehouseLocationId",
                table: "ProductionMaterialReservations",
                columns: new[] { "CompanyId", "WarehouseLocationId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionPlanningCalendarDays_CompanyId_WorkDate",
                table: "ProductionPlanningCalendarDays",
                columns: new[] { "CompanyId", "WorkDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionPlanningLines_CompanyId_DemandId",
                table: "ProductionPlanningLines",
                columns: new[] { "CompanyId", "DemandId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionPlanningLines_CompanyId_PlanningRunId_DemandId",
                table: "ProductionPlanningLines",
                columns: new[] { "CompanyId", "PlanningRunId", "DemandId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionPlanningLines_CompanyId_ProductItemId",
                table: "ProductionPlanningLines",
                columns: new[] { "CompanyId", "ProductItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionPlanningRuns_CompanyId_RunNumber",
                table: "ProductionPlanningRuns",
                columns: new[] { "CompanyId", "RunNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionPlanningRuns_CompanyId_Status_HorizonStartUtc_HorizonEndUtc",
                table: "ProductionPlanningRuns",
                columns: new[] { "CompanyId", "Status", "HorizonStartUtc", "HorizonEndUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRoutingOperations_CompanyId_ProductItemId_Sequence_EffectiveFromUtc",
                table: "ProductionRoutingOperations",
                columns: new[] { "CompanyId", "ProductItemId", "Sequence", "EffectiveFromUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionRoutingOperations_CompanyId_WorkCenterId",
                table: "ProductionRoutingOperations",
                columns: new[] { "CompanyId", "WorkCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionWorkCenters_CompanyId_Code",
                table: "ProductionWorkCenters",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrders_ProductionPlanningLines_CompanyId_PlanningLineId",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "PlanningLineId" },
                principalTable: "ProductionPlanningLines",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_ProductionOrders_ProductionPlanningRuns_CompanyId_PlanningRunId",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "PlanningRunId" },
                principalTable: "ProductionPlanningRuns",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrders_ProductionPlanningLines_CompanyId_PlanningLineId",
                table: "ProductionOrders");

            migrationBuilder.DropForeignKey(
                name: "FK_ProductionOrders_ProductionPlanningRuns_CompanyId_PlanningRunId",
                table: "ProductionOrders");

            migrationBuilder.DropTable(
                name: "ProductionCapacityLoads");

            migrationBuilder.DropTable(
                name: "ProductionMaterialRequirements");

            migrationBuilder.DropTable(
                name: "ProductionMaterialReservations");

            migrationBuilder.DropTable(
                name: "ProductionPlanningCalendarDays");

            migrationBuilder.DropTable(
                name: "ProductionRoutingOperations");

            migrationBuilder.DropTable(
                name: "ProductionPlanningLines");

            migrationBuilder.DropTable(
                name: "ProductionWorkCenters");

            migrationBuilder.DropTable(
                name: "ProductionDemands");

            migrationBuilder.DropTable(
                name: "ProductionPlanningRuns");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrders_CompanyId_PlanningLineId",
                table: "ProductionOrders");

            migrationBuilder.DropIndex(
                name: "IX_ProductionOrders_CompanyId_PlanningRunId",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "PlanningLineId",
                table: "ProductionOrders");

            migrationBuilder.DropColumn(
                name: "PlanningRunId",
                table: "ProductionOrders");
        }
    }
}
