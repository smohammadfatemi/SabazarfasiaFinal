using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProductionCostingSnapshots : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProductionCostingSnapshots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ValuationMethod = table.Column<int>(type: "int", nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TotalCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AllocatedCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WorkInProcessCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CalculatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CalculatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCostingSnapshots", x => x.Id);
                    table.UniqueConstraint("AK_ProductionCostingSnapshots_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProductionCostingSnapshots_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProductionCostingSnapshotLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SnapshotId = table.Column<long>(type: "bigint", nullable: false),
                    ProductionOrderId = table.Column<long>(type: "bigint", nullable: false),
                    SourceType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceId = table.Column<long>(type: "bigint", nullable: false),
                    Category = table.Column<int>(type: "int", nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    SourceAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AllocatedAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    WorkInProcessAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FinishedLotId = table.Column<long>(type: "bigint", nullable: true),
                    OutputQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionCostingSnapshotLines", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ProductionCostingSnapshotLines_InventoryLots_CompanyId_FinishedLotId",
                        columns: x => new { x.CompanyId, x.FinishedLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionCostingSnapshotLines_ProductionCostingSnapshots_CompanyId_SnapshotId",
                        columns: x => new { x.CompanyId, x.SnapshotId },
                        principalTable: "ProductionCostingSnapshots",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProductionCostingSnapshotLines_ProductionOrders_CompanyId_ProductionOrderId",
                        columns: x => new { x.CompanyId, x.ProductionOrderId },
                        principalTable: "ProductionOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostingSnapshotLines_CompanyId_FinishedLotId",
                table: "ProductionCostingSnapshotLines",
                columns: new[] { "CompanyId", "FinishedLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostingSnapshotLines_CompanyId_ProductionOrderId",
                table: "ProductionCostingSnapshotLines",
                columns: new[] { "CompanyId", "ProductionOrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostingSnapshotLines_CompanyId_SnapshotId_FinishedLotId_SourceType_SourceId",
                table: "ProductionCostingSnapshotLines",
                columns: new[] { "CompanyId", "SnapshotId", "FinishedLotId", "SourceType", "SourceId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionCostingSnapshots_CompanyId_ProductionOrderId_Version",
                table: "ProductionCostingSnapshots",
                columns: new[] { "CompanyId", "ProductionOrderId", "Version" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductionCostingSnapshotLines");

            migrationBuilder.DropTable(
                name: "ProductionCostingSnapshots");
        }
    }
}
