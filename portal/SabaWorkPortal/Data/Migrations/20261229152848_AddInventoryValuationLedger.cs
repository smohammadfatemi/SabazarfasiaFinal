using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryValuationLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_ProductionMaterialIssues_CompanyId_Id",
                table: "ProductionMaterialIssues",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateTable(
                name: "InventoryValuationLayers",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    InventoryLotId = table.Column<long>(type: "bigint", nullable: false),
                    WarehouseLocationId = table.Column<int>(type: "int", nullable: false),
                    SourceMovementId = table.Column<long>(type: "bigint", nullable: false),
                    OriginalQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    RemainingQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ValuationMethod = table.Column<int>(type: "int", nullable: false),
                    EffectiveAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryValuationLayers", x => x.Id);
                    table.UniqueConstraint("AK_InventoryValuationLayers_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_InventoryValuationLayers_Quantities", "[OriginalQuantity] > 0 AND [RemainingQuantity] >= 0 AND [RemainingQuantity] <= [OriginalQuantity]");
                    table.ForeignKey(
                        name: "FK_InventoryValuationLayers_InventoryLots_CompanyId_InventoryItemId_InventoryLotId",
                        columns: x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationLayers_InventoryMovements_CompanyId_SourceMovementId",
                        columns: x => new { x.CompanyId, x.SourceMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationLayers_WarehouseLocations_CompanyId_WarehouseLocationId",
                        columns: x => new { x.CompanyId, x.WarehouseLocationId },
                        principalTable: "WarehouseLocations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "InventoryValuationAllocations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InventoryValuationLayerId = table.Column<long>(type: "bigint", nullable: false),
                    InventoryMovementId = table.Column<long>(type: "bigint", nullable: false),
                    ProductionMaterialIssueId = table.Column<long>(type: "bigint", nullable: true),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCostSnapshot = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ExtendedCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ValuationMethod = table.Column<int>(type: "int", nullable: false),
                    AllocatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryValuationAllocations", x => x.Id);
                    table.UniqueConstraint("AK_InventoryValuationAllocations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_InventoryValuationAllocations_Quantity_Positive", "[Quantity] > 0");
                    table.ForeignKey(
                        name: "FK_InventoryValuationAllocations_InventoryMovements_CompanyId_InventoryMovementId",
                        columns: x => new { x.CompanyId, x.InventoryMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationAllocations_InventoryValuationLayers_CompanyId_InventoryValuationLayerId",
                        columns: x => new { x.CompanyId, x.InventoryValuationLayerId },
                        principalTable: "InventoryValuationLayers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationAllocations_ProductionMaterialIssues_CompanyId_ProductionMaterialIssueId",
                        columns: x => new { x.CompanyId, x.ProductionMaterialIssueId },
                        principalTable: "ProductionMaterialIssues",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationAllocations_CompanyId_InventoryMovementId",
                table: "InventoryValuationAllocations",
                columns: new[] { "CompanyId", "InventoryMovementId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationAllocations_CompanyId_InventoryValuationLayerId",
                table: "InventoryValuationAllocations",
                columns: new[] { "CompanyId", "InventoryValuationLayerId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationAllocations_CompanyId_ProductionMaterialIssueId",
                table: "InventoryValuationAllocations",
                columns: new[] { "CompanyId", "ProductionMaterialIssueId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationLayers_CompanyId_InventoryItemId_InventoryLotId",
                table: "InventoryValuationLayers",
                columns: new[] { "CompanyId", "InventoryItemId", "InventoryLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationLayers_CompanyId_InventoryItemId_WarehouseLocationId_EffectiveAtUtc",
                table: "InventoryValuationLayers",
                columns: new[] { "CompanyId", "InventoryItemId", "WarehouseLocationId", "EffectiveAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationLayers_CompanyId_SourceMovementId",
                table: "InventoryValuationLayers",
                columns: new[] { "CompanyId", "SourceMovementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationLayers_CompanyId_WarehouseLocationId",
                table: "InventoryValuationLayers",
                columns: new[] { "CompanyId", "WarehouseLocationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryValuationAllocations");

            migrationBuilder.DropTable(
                name: "InventoryValuationLayers");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ProductionMaterialIssues_CompanyId_Id",
                table: "ProductionMaterialIssues");
        }
    }
}
