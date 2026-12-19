using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProcurementGoodsReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ProcurementGoodsReceipts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ReceiptNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    PurchaseOrderId = table.Column<int>(type: "int", nullable: false),
                    SupplierDeliveryNote = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReceivedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementGoodsReceipts", x => x.Id);
                    table.UniqueConstraint("AK_ProcurementGoodsReceipts_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcurementGoodsReceipts_PurchaseOrders_CompanyId_PurchaseOrderId",
                        columns: x => new { x.CompanyId, x.PurchaseOrderId },
                        principalTable: "PurchaseOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ProcurementGoodsReceiptLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ReceiptId = table.Column<int>(type: "int", nullable: false),
                    PurchaseOrderLineId = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    InventoryLotId = table.Column<long>(type: "bigint", nullable: false),
                    InventoryMovementId = table.Column<long>(type: "bigint", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    UnitCost = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProcurementGoodsReceiptLines", x => x.Id);
                    table.UniqueConstraint("AK_ProcurementGoodsReceiptLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_ProcurementGoodsReceiptLines_InventoryLots_CompanyId_InventoryItemId_InventoryLotId",
                        columns: x => new { x.CompanyId, x.InventoryItemId, x.InventoryLotId },
                        principalTable: "InventoryLots",
                        principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementGoodsReceiptLines_InventoryMovements_CompanyId_InventoryMovementId",
                        columns: x => new { x.CompanyId, x.InventoryMovementId },
                        principalTable: "InventoryMovements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProcurementGoodsReceiptLines_ProcurementGoodsReceipts_CompanyId_ReceiptId",
                        columns: x => new { x.CompanyId, x.ReceiptId },
                        principalTable: "ProcurementGoodsReceipts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ProcurementGoodsReceiptLines_PurchaseOrderLines_CompanyId_PurchaseOrderLineId",
                        columns: x => new { x.CompanyId, x.PurchaseOrderLineId },
                        principalTable: "PurchaseOrderLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementGoodsReceiptLines_CompanyId_InventoryItemId_InventoryLotId",
                table: "ProcurementGoodsReceiptLines",
                columns: new[] { "CompanyId", "InventoryItemId", "InventoryLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementGoodsReceiptLines_CompanyId_InventoryMovementId",
                table: "ProcurementGoodsReceiptLines",
                columns: new[] { "CompanyId", "InventoryMovementId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementGoodsReceiptLines_CompanyId_PurchaseOrderLineId",
                table: "ProcurementGoodsReceiptLines",
                columns: new[] { "CompanyId", "PurchaseOrderLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementGoodsReceiptLines_CompanyId_ReceiptId_PurchaseOrderLineId",
                table: "ProcurementGoodsReceiptLines",
                columns: new[] { "CompanyId", "ReceiptId", "PurchaseOrderLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementGoodsReceipts_CompanyId_PurchaseOrderId_ReceivedAtUtc",
                table: "ProcurementGoodsReceipts",
                columns: new[] { "CompanyId", "PurchaseOrderId", "ReceivedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ProcurementGoodsReceipts_CompanyId_ReceiptNumber",
                table: "ProcurementGoodsReceipts",
                columns: new[] { "CompanyId", "ReceiptNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProcurementGoodsReceiptLines");

            migrationBuilder.DropTable(
                name: "ProcurementGoodsReceipts");
        }
    }
}
