using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryValuationTransferLine : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "InventoryValuationTransferLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    TransferReference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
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
                    table.PrimaryKey("PK_InventoryValuationTransferLines", x => x.Id);
                    table.UniqueConstraint("AK_InventoryValuationTransferLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_InventoryValuationTransferLines_Amounts", "[Quantity] > 0 AND [UnitCostSnapshot] >= 0 AND [ExtendedCost] >= 0");
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferLines_InventoryMovements_CompanyId_DestinationMovementId",
                        columns: x => new { x.CompanyId, x.DestinationMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferLines_InventoryMovements_CompanyId_SourceMovementId",
                        columns: x => new { x.CompanyId, x.SourceMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferLines_InventoryValuationLayers_CompanyId_DestinationValuationLayerId",
                        columns: x => new { x.CompanyId, x.DestinationValuationLayerId },
                        principalTable: "InventoryValuationLayers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_InventoryValuationTransferLines_InventoryValuationLayers_CompanyId_SourceValuationLayerId",
                        columns: x => new { x.CompanyId, x.SourceValuationLayerId },
                        principalTable: "InventoryValuationLayers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferLines_CompanyId_DestinationMovementId",
                table: "InventoryValuationTransferLines",
                columns: new[] { "CompanyId", "DestinationMovementId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferLines_CompanyId_DestinationValuationLayerId",
                table: "InventoryValuationTransferLines",
                columns: new[] { "CompanyId", "DestinationValuationLayerId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferLines_CompanyId_SourceMovementId",
                table: "InventoryValuationTransferLines",
                columns: new[] { "CompanyId", "SourceMovementId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferLines_CompanyId_SourceValuationLayerId",
                table: "InventoryValuationTransferLines",
                columns: new[] { "CompanyId", "SourceValuationLayerId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryValuationTransferLines_CompanyId_TransferReference_SourceValuationLayerId",
                table: "InventoryValuationTransferLines",
                columns: new[] { "CompanyId", "TransferReference", "SourceValuationLayerId" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "InventoryValuationTransferLines");
        }
    }
}
