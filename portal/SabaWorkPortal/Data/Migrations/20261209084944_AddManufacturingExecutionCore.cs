using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddManufacturingExecutionCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ManufacturingBoms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductItemId = table.Column<int>(type: "int", nullable: false),
                    Version = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OutputQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturingBoms", x => x.Id);
                    table.UniqueConstraint("AK_ManufacturingBoms_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ManufacturingBoms_InventoryItems_CompanyId_ProductItemId",
                        columns: x => new { x.CompanyId, x.ProductItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ManufacturingCorrectiveActions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: true),
                    SourceLotId = table.Column<long>(type: "bigint", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RootCause = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    CorrectiveAction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    EffectivenessEvidence = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EffectivenessScore = table.Column<decimal>(type: "decimal(5,2)", precision: 5, scale: 2, nullable: true),
                    EffectivenessVerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturingCorrectiveActions", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "ManufacturingBomLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    BomId = table.Column<int>(type: "int", nullable: false),
                    ComponentItemId = table.Column<int>(type: "int", nullable: false),
                    QuantityPerOutput = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapAllowancePercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ManufacturingBomLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ManufacturingBomLines_InventoryItems_CompanyId_ComponentItemId",
                        columns: x => new { x.CompanyId, x.ComponentItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ManufacturingBomLines_ManufacturingBoms_CompanyId_BomId",
                        columns: x => new { x.CompanyId, x.BomId },
                        principalTable: "ManufacturingBoms",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrders",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    OrderNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    BomId = table.Column<int>(type: "int", nullable: false),
                    ProductItemId = table.Column<int>(type: "int", nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    GoodQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PlannedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrders", x => x.Id);
                    table.UniqueConstraint("AK_ProductionOrders_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductionOrders_InventoryItems_CompanyId_ProductItemId",
                        columns: x => new { x.CompanyId, x.ProductItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ManufacturingBoms_CompanyId_BomId",
                        columns: x => new { x.CompanyId, x.BomId },
                        principalTable: "ManufacturingBoms",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionCostEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCostEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionCostEntries_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionMaterialIssues",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    ComponentItemId = table.Column<int>(type: "int", nullable: false),
                    InventoryLotId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCostSnapshot = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ExtendedCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IssuedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IssuedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionMaterialIssues", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialIssues_InventoryLots_CompanyId_ComponentItemId_InventoryLotId",
                        columns: x => new { x.CompanyId, x.ComponentItemId, x.InventoryLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionMaterialIssues_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOperationEntries",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    OperationCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OperationName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    PlannedMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ActualMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    LaborMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    MachineMinutes = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    EnergyKwh = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    InputQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    GoodQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ReworkQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOperationEntries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionOperationEntries_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOutputs",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    FinishedLotId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ProducedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOutputs", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionOutputs_InventoryLots_CompanyId_FinishedLotId",
                        columns: x => new { x.CompanyId, x.FinishedLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionOutputs_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturingBomLines_CompanyId_BomId_Sequence",
                table: "ManufacturingBomLines",
                columns: new[] { "CompanyId", "BomId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturingBomLines_CompanyId_ComponentItemId",
                table: "ManufacturingBomLines",
                columns: new[] { "CompanyId", "ComponentItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturingBoms_CompanyId_ProductItemId_Version",
                table: "ManufacturingBoms",
                columns: new[] { "CompanyId", "ProductItemId", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ManufacturingCorrectiveActions_CompanyId_Status_DueAtUtc",
                table: "ManufacturingCorrectiveActions",
                columns: new[] { "CompanyId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostEntries_CompanyId_ProductionOrderId_Category_OccurredAtUtc",
                table: "ProductionCostEntries",
                columns: new[] { "CompanyId", "ProductionOrderId", "Category", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialIssues_CompanyId_ComponentItemId_InventoryLotId",
                table: "ProductionMaterialIssues",
                columns: new[] { "CompanyId", "ComponentItemId", "InventoryLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionMaterialIssues_CompanyId_ProductionOrderId_ComponentItemId_IssuedAtUtc",
                table: "ProductionMaterialIssues",
                columns: new[] { "CompanyId", "ProductionOrderId", "ComponentItemId", "IssuedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOperationEntries_CompanyId_ProductionOrderId_Sequence_StartedAtUtc",
                table: "ProductionOperationEntries",
                columns: new[] { "CompanyId", "ProductionOrderId", "Sequence", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_BomId",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "BomId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_OrderNumber",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "OrderNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_ProductItemId",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "ProductItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOutputs_CompanyId_FinishedLotId",
                table: "ProductionOutputs",
                columns: new[] { "CompanyId", "FinishedLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOutputs_CompanyId_ProductionOrderId_ProducedAtUtc",
                table: "ProductionOutputs",
                columns: new[] { "CompanyId", "ProductionOrderId", "ProducedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ManufacturingBomLines");

            migrationBuilder.DropTable(
                name: "ManufacturingCorrectiveActions");

            migrationBuilder.DropTable(
                name: "ProductionCostEntries");

            migrationBuilder.DropTable(
                name: "ProductionMaterialIssues");

            migrationBuilder.DropTable(
                name: "ProductionOperationEntries");

            migrationBuilder.DropTable(
                name: "ProductionOutputs");

            migrationBuilder.DropTable(
                name: "ProductionOrders");

            migrationBuilder.DropTable(
                name: "ManufacturingBoms");
        }
    }
}

[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]