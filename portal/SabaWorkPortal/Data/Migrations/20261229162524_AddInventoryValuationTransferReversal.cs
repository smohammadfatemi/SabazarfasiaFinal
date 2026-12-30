using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryValuationTransferReversal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InventoryValuationTransferReversals",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    OriginalTransferLineId = table.Column<long>(type: "bigint", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ReversalReference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SourceMovementId = table.Column<long>(type: "bigint", nullable: false),
                    DestinationMovementId = table.Column<long>(type: "bigint", nullable: false),
                    SourceValuationLayerId = table.Column<long>(type: "bigint", nullable: false),
                    DestinationValuationLayerId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCostSnapshot = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ExtendedCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryValuationTransferReversals", x => x.Id);
                    table.UniqueConstraint("AK_InventoryValuationTransferReversals_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_InventoryValuationTransferReversals_Amounts", "[Quantity] > 0 AND [UnitCostSnapshot] >= 0 AND [ExtendedCost] >= 0");
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferReversals_InventoryMovements_CompanyId_DestinationMovementId",
                        columns: x => new { x.CompanyId, x.DestinationMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferReversals_InventoryMovements_CompanyId_SourceMovementId",
                        columns: x => new { x.CompanyId, x.SourceMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferReversals_InventoryValuationLayers_CompanyId_DestinationValuationLayerId",
                        columns: x => new { x.CompanyId, x.DestinationValuationLayerId },
                        principalTable: "InventoryValuationLayers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferReversals_InventoryValuationLayers_CompanyId_SourceValuationLayerId",
                        columns: x => new { x.CompanyId, x.SourceValuationLayerId },
                        principalTable: "InventoryValuationLayers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferReversals_InventoryValuationTransferLines_CompanyId_OriginalTransferLineId",
                        columns: x => new { x.CompanyId, x.OriginalTransferLineId },
                        principalTable: "InventoryValuationTransferLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferReversals_CompanyId_DestinationMovementId",
                table: "InventoryValuationTransferReversals",
                columns: new[] { "CompanyId", "DestinationMovementId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferReversals_CompanyId_DestinationValuationLayerId",
                table: "InventoryValuationTransferReversals",
                columns: new[] { "CompanyId", "DestinationValuationLayerId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferReversals_CompanyId_IdempotencyKey_OriginalTransferLineId",
                table: "InventoryValuationTransferReversals",
                columns: new[] { "CompanyId", "IdempotencyKey", "OriginalTransferLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferReversals_CompanyId_OriginalTransferLineId",
                table: "InventoryValuationTransferReversals",
                columns: new[] { "CompanyId", "OriginalTransferLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferReversals_CompanyId_SourceMovementId",
                table: "InventoryValuationTransferReversals",
                columns: new[] { "CompanyId", "SourceMovementId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferReversals_CompanyId_SourceValuationLayerId",
                table: "InventoryValuationTransferReversals",
                columns: new[] { "CompanyId", "SourceValuationLayerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryValuationTransferReversals");
        }
    }
}
