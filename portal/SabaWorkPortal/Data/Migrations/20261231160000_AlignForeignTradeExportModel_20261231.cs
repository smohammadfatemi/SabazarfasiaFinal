using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AlignForeignTradeExportModel_20261231 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_ForeignExportShipments_CompanyId_ForeignExportOrderId_ForeignCustomsDeclarationId",
                table: "ForeignExportShipments",
                columns: new[] { "CompanyId", "ForeignExportOrderId", "ForeignCustomsDeclarationId" });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignExportShipments_CompanyId_SalesOrderId_ForeignExportOrderId",
                table: "ForeignExportShipments",
                columns: new[] { "CompanyId", "SalesOrderId", "ForeignExportOrderId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ForeignExportShipments_CompanyId_ForeignExportOrderId_ForeignCustomsDeclarationId",
                table: "ForeignExportShipments");

            migrationBuilder.DropIndex(
                name: "IX_ForeignExportShipments_CompanyId_SalesOrderId_ForeignExportOrderId",
                table: "ForeignExportShipments");
        }
    }
}
