using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddForeignExportDirectCosts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ForeignExportCosts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ForeignExportOrderId = table.Column<int>(type: "int", nullable: false),
                    ShipmentId = table.Column<int>(type: "int", nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    VendorName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    InvoiceReference = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ExpenseDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    RateToBaseSnapshot = table.Column<decimal>(type: "decimal(19,8)", precision: 19, scale: 8, nullable: false),
                    BaseAmountSnapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    VoidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VoidReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForeignExportCosts", x => x.Id);
                    table.UniqueConstraint("AK_ForeignExportCosts_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ForeignExportCosts_Amounts", "[Amount] > 0 AND [RateToBaseSnapshot] > 0 AND [BaseAmountSnapshot] > 0");
                    table.CheckConstraint("CK_ForeignExportCosts_Category", "[Category] BETWEEN 0 AND 7");
                    table.CheckConstraint("CK_ForeignExportCosts_Status", "[Status] BETWEEN 0 AND 2");
                    table.ForeignKey(
                        name: "FK_ForeignExportCosts_ForeignExportOrders_CompanyId_ForeignExportOrderId",
                        columns: x => new { x.CompanyId, x.ForeignExportOrderId },
                        principalTable: "ForeignExportOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ForeignExportCosts_ForeignExportShipments_CompanyId_ShipmentId",
                        columns: x => new { x.CompanyId, x.ShipmentId },
                        principalTable: "ForeignExportShipments",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignExportCosts_CompanyId_ForeignExportOrderId_Status_ExpenseDate",
                table: "ForeignExportCosts",
                columns: new[] { "CompanyId", "ForeignExportOrderId", "Status", "ExpenseDate" });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignExportCosts_CompanyId_ShipmentId_ExpenseDate",
                table: "ForeignExportCosts",
                columns: new[] { "CompanyId", "ShipmentId", "ExpenseDate" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ForeignExportCosts");
        }
    }
}
