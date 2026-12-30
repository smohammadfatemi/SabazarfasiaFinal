using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceAssetMasterData : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinanceAssetDepreciationTables",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Method = table.Column<int>(type: "int", nullable: false),
                    RatePercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAssetDepreciationTables", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAssetDepreciationTables_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceAssetDepreciationTables_RatePercent", "[RatePercent] >= 0 AND [RatePercent] <= 100");
                });

            migrationBuilder.CreateTable(
                name: "FinanceAssetGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    AssetAccountId = table.Column<int>(type: "int", nullable: true),
                    AssetFinancialAccountId = table.Column<int>(type: "int", nullable: true),
                    CostCenterId = table.Column<int>(type: "int", nullable: true),
                    ProjectId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAssetGroups", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAssetGroups_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceAssetGroups_FinanceAccounts_CompanyId_AssetAccountId",
                        columns: x => new { x.CompanyId, x.AssetAccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAssetGroups_FinanceCostCenters_CompanyId_CostCenterId",
                        columns: x => new { x.CompanyId, x.CostCenterId },
                        principalTable: "FinanceCostCenters",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceAssetSubGroups",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    AssetGroupId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DepreciationTableId = table.Column<int>(type: "int", nullable: false),
                    AssetAccountId = table.Column<int>(type: "int", nullable: false),
                    AccumulatedDepreciationAccountId = table.Column<int>(type: "int", nullable: false),
                    DepreciationExpenseAccountId = table.Column<int>(type: "int", nullable: false),
                    CostCenterId = table.Column<int>(type: "int", nullable: true),
                    ProjectId = table.Column<int>(type: "int", nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAssetSubGroups", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAssetSubGroups_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceAssetSubGroups_FinanceAccounts_CompanyId_AccumulatedDepreciationAccountId",
                        columns: x => new { x.CompanyId, x.AccumulatedDepreciationAccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAssetSubGroups_FinanceAccounts_CompanyId_AssetAccountId",
                        columns: x => new { x.CompanyId, x.AssetAccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAssetSubGroups_FinanceAccounts_CompanyId_DepreciationExpenseAccountId",
                        columns: x => new { x.CompanyId, x.DepreciationExpenseAccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAssetSubGroups_FinanceAssetDepreciationTables_CompanyId_DepreciationTableId",
                        columns: x => new { x.CompanyId, x.DepreciationTableId },
                        principalTable: "FinanceAssetDepreciationTables",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAssetSubGroups_FinanceAssetGroups_CompanyId_AssetGroupId",
                        columns: x => new { x.CompanyId, x.AssetGroupId },
                        principalTable: "FinanceAssetGroups",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceAssetSubGroups_FinanceCostCenters_CompanyId_CostCenterId",
                        columns: x => new { x.CompanyId, x.CostCenterId },
                        principalTable: "FinanceCostCenters",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetDepreciationTables_CompanyId_Code",
                table: "FinanceAssetDepreciationTables",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetGroups_CompanyId_AssetAccountId",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "AssetAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetGroups_CompanyId_Code",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetGroups_CompanyId_CostCenterId",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "CostCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AssetAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AssetAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AssetGroupId_Code",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AssetGroupId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_CostCenterId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "CostCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationTableId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationTableId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinanceAssetSubGroups");

            migrationBuilder.DropTable(
                name: "FinanceAssetDepreciationTables");

            migrationBuilder.DropTable(
                name: "FinanceAssetGroups");
        }
    }
}
