using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class LinkFinanceFixedAssetsToAssetGroups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetGroupId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssetSubGroupId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AssetGroupId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AssetGroupId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AssetSubGroupId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AssetSubGroupId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetGroups_CompanyId_AssetGroupId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AssetGroupId" },
                principalTable: "FinanceAssetGroups",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetSubGroups_CompanyId_AssetSubGroupId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AssetSubGroupId" },
                principalTable: "FinanceAssetSubGroups",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetGroups_CompanyId_AssetGroupId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetSubGroups_CompanyId_AssetSubGroupId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AssetGroupId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AssetSubGroupId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AssetGroupId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AssetSubGroupId",
                table: "FinanceFixedAssets");
        }
    }
}
