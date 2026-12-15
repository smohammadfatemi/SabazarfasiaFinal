using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceFixedAssetTraceability : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AcquisitionDocumentNumber",
                table: "FinanceFixedAssets",
                type: "nvarchar(80)",
                maxLength: 80,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "AssetTag",
                table: "FinanceFixedAssets",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CostCenterId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LocationCode",
                table: "FinanceFixedAssets",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SerialNumber",
                table: "FinanceFixedAssets",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "SupplierName",
                table: "FinanceFixedAssets",
                type: "nvarchar(160)",
                maxLength: 160,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AssetTag",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AssetTag" },
                unique: true,
                filter: "[AssetTag] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_CostCenterId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "CostCenterId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_CostCenterId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "CostCenterId" },
                principalTable: "FinanceCostCenters",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_CostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AssetTag",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_CostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AcquisitionDocumentNumber",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AssetTag",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "CostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "LocationCode",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "SerialNumber",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "SupplierName",
                table: "FinanceFixedAssets");
        }
    }
}
