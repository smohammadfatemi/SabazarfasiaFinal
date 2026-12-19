using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryLotTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                table: "InventoryMovements",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,3)",
                oldPrecision: 18,
                oldScale: 3);

            migrationBuilder.AddColumn<long>(
                name: "InventoryLotId",
                table: "InventoryMovements",
                type: "bigint",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "InventoryLots",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InventoryItemId = table.Column<int>(type: "int", nullable: false),
                    LotCode = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    SupplierName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    SupplierLotCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ReceivingDocumentNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ReceivedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                    QualityStatus = table.Column<int>(type: "int", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryLots", x => x.Id);
                    table.UniqueConstraint("AK_InventoryLots_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.UniqueConstraint("AK_InventoryLots_CompanyId_InventoryItemId_Id", x => new { x.CompanyId, x.InventoryItemId, x.Id });
                    table.ForeignKey(
                        name: "FK_InventoryLots_InventoryItems_CompanyId_InventoryItemId",
                        columns: x => new { x.CompanyId, x.InventoryItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryMovements_CompanyId_InventoryItemId_InventoryLotId",
                table: "InventoryMovements",
                columns: new[] { "CompanyId", "InventoryItemId", "InventoryLotId" });

            migrationBuilder.CreateIndex(
                name: "IX_InventoryLots_CompanyId_InventoryItemId_LotCode",
                table: "InventoryLots",
                columns: new[] { "CompanyId", "InventoryItemId", "LotCode" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_InventoryMovements_InventoryLots_CompanyId_InventoryItemId_InventoryLotId",
                table: "InventoryMovements",
                columns: new[] { "CompanyId", "InventoryItemId", "InventoryLotId" },
                principalTable: "InventoryLots",
                principalColumns: new[] { "CompanyId", "InventoryItemId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_InventoryMovements_InventoryLots_CompanyId_InventoryItemId_InventoryLotId",
                table: "InventoryMovements");

            migrationBuilder.DropTable(
                name: "InventoryLots");

            migrationBuilder.DropIndex(
                name: "IX_InventoryMovements_CompanyId_InventoryItemId_InventoryLotId",
                table: "InventoryMovements");

            migrationBuilder.DropColumn(
                name: "InventoryLotId",
                table: "InventoryMovements");

            migrationBuilder.AlterColumn<decimal>(
                name: "Quantity",
                table: "InventoryMovements",
                type: "decimal(18,3)",
                precision: 18,
                scale: 3,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,6)",
                oldPrecision: 18,
                oldScale: 6);
        }
    }
}