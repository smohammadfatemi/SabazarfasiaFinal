using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class CompleteFixedAssetMasterDataAndAccountingDimensions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AccumulatedDepreciationCostCenterId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccumulatedDepreciationDetailAccountId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccumulatedDepreciationProjectId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "CurrentAgeYears",
                table: "FinanceFixedAssets",
                type: "decimal(9,2)",
                precision: 9,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationExpenseCostCenterId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationExpenseDetailAccountId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationExpenseProjectId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DepreciationRatePercent",
                table: "FinanceFixedAssets",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationTableId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DetailAccountId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PictureReference",
                table: "FinanceFixedAssets",
                type: "nvarchar(255)",
                maxLength: 255,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreviousAssetCode",
                table: "FinanceFixedAssets",
                type: "nvarchar(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ProjectId",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SystemConditionCode",
                table: "FinanceFixedAssets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "NewConditionCode",
                table: "FinanceFixedAssetOperations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PreviousConditionCode",
                table: "FinanceFixedAssetOperations",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccumulatedDepreciationCostCenterId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccumulatedDepreciationFinancialAccountId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AccumulatedDepreciationProjectId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "AssetFinancialAccountId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationExpenseCostCenterId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationExpenseFinancialAccountId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DepreciationExpenseProjectId",
                table: "FinanceAssetSubGroups",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "FinanceAssetLocationCodeLengths",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    Length = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceAssetLocationCodeLengths", x => x.Id);
                    table.UniqueConstraint("AK_FinanceAssetLocationCodeLengths_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceAssetLocationCodeLengths_Range", "[Level] BETWEEN 1 AND 4 AND [Length] BETWEEN 1 AND 8");
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AccumulatedDepreciationCostCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AccumulatedDepreciationDetailAccountId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AccumulatedDepreciationDetailAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AccumulatedDepreciationProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationExpenseCostCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationExpenseDetailAccountId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationExpenseDetailAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationExpenseProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationTableId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationTableId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DetailAccountId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DetailAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceFixedAssets_CompanyId_ProjectId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "ProjectId" });

            migrationBuilder.AddCheckConstraint(
                name: "CK_FinanceFixedAssets_ConditionAge",
                table: "FinanceFixedAssets",
                sql: "([ConditionCode] IS NULL OR [ConditionCode] BETWEEN 0 AND 10) AND ([SystemConditionCode] IS NULL OR [SystemConditionCode] BETWEEN 0 AND 10) AND ([EffectiveAgeYears] IS NULL OR [EffectiveAgeYears] >= 0) AND ([CurrentAgeYears] IS NULL OR [CurrentAgeYears] >= 0)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FinanceFixedAssetParts_Cost",
                table: "FinanceFixedAssetParts",
                sql: "[AcquisitionCost] > 0 AND [AccumulatedDepreciation] >= 0 AND [AccumulatedDepreciation] <= [AcquisitionCost]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_FinanceFixedAssetOperations_Values",
                table: "FinanceFixedAssetOperations",
                sql: "[OperationType] IN ('LocationTransfer', 'CustodyTransfer', 'RepairRecord', 'ConditionChange') AND ([Amount] IS NULL OR [Amount] >= 0) AND ([NewConditionCode] IS NULL OR [NewConditionCode] BETWEEN 0 AND 10)");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationCostCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationFinancialAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationFinancialAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AssetFinancialAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseCostCenterId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseFinancialAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseFinancialAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_ProjectId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetGroups_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "AssetFinancialAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetGroups_CompanyId_ProjectId",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceAssetLocationCodeLengths_CompanyId_Level",
                table: "FinanceAssetLocationCodeLengths",
                columns: new[] { "CompanyId", "Level" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetGroups_FinanceDetailAccounts_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "AssetFinancialAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetGroups_Projects_CompanyId_ProjectId",
                table: "FinanceAssetGroups",
                columns: new[] { "CompanyId", "ProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceCostCenters_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationCostCenterId" },
                principalTable: "FinanceCostCenters",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceCostCenters_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseCostCenterId" },
                principalTable: "FinanceCostCenters",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceDetailAccounts_CompanyId_AccumulatedDepreciationFinancialAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationFinancialAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceDetailAccounts_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AssetFinancialAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceDetailAccounts_CompanyId_DepreciationExpenseFinancialAccountId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseFinancialAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_Projects_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "AccumulatedDepreciationProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_Projects_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "DepreciationExpenseProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceAssetSubGroups_Projects_CompanyId_ProjectId",
                table: "FinanceAssetSubGroups",
                columns: new[] { "CompanyId", "ProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetDepreciationTables_CompanyId_DepreciationTableId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationTableId" },
                principalTable: "FinanceAssetDepreciationTables",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AccumulatedDepreciationCostCenterId" },
                principalTable: "FinanceCostCenters",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationExpenseCostCenterId" },
                principalTable: "FinanceCostCenters",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceDetailAccounts_CompanyId_AccumulatedDepreciationDetailAccountId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AccumulatedDepreciationDetailAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceDetailAccounts_CompanyId_DepreciationExpenseDetailAccountId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationExpenseDetailAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_FinanceDetailAccounts_CompanyId_DetailAccountId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DetailAccountId" },
                principalTable: "FinanceDetailAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_Projects_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "AccumulatedDepreciationProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_Projects_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "DepreciationExpenseProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceFixedAssets_Projects_CompanyId_ProjectId",
                table: "FinanceFixedAssets",
                columns: new[] { "CompanyId", "ProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetGroups_FinanceDetailAccounts_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetGroups_Projects_CompanyId_ProjectId",
                table: "FinanceAssetGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceCostCenters_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceCostCenters_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceDetailAccounts_CompanyId_AccumulatedDepreciationFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceDetailAccounts_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_FinanceDetailAccounts_CompanyId_DepreciationExpenseFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_Projects_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_Projects_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceAssetSubGroups_Projects_CompanyId_ProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceAssetDepreciationTables_CompanyId_DepreciationTableId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceCostCenters_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceDetailAccounts_CompanyId_AccumulatedDepreciationDetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceDetailAccounts_CompanyId_DepreciationExpenseDetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_FinanceDetailAccounts_CompanyId_DetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_Projects_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_Projects_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceFixedAssets_Projects_CompanyId_ProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropTable(
                name: "FinanceAssetLocationCodeLengths");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AccumulatedDepreciationDetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationExpenseDetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DepreciationTableId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_DetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropIndex(
                name: "IX_FinanceFixedAssets_CompanyId_ProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FinanceFixedAssets_ConditionAge",
                table: "FinanceFixedAssets");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FinanceFixedAssetParts_Cost",
                table: "FinanceFixedAssetParts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_FinanceFixedAssetOperations_Values",
                table: "FinanceFixedAssetOperations");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationCostCenterId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AccumulatedDepreciationProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseCostCenterId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_DepreciationExpenseProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetSubGroups_CompanyId_ProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetGroups_CompanyId_AssetFinancialAccountId",
                table: "FinanceAssetGroups");

            migrationBuilder.DropIndex(
                name: "IX_FinanceAssetGroups_CompanyId_ProjectId",
                table: "FinanceAssetGroups");

            migrationBuilder.DropColumn(
                name: "AccumulatedDepreciationCostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AccumulatedDepreciationDetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "AccumulatedDepreciationProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "CurrentAgeYears",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "DepreciationExpenseCostCenterId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "DepreciationExpenseDetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "DepreciationExpenseProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "DepreciationRatePercent",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "DepreciationTableId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "DetailAccountId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "PictureReference",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "PreviousAssetCode",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "ProjectId",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "SystemConditionCode",
                table: "FinanceFixedAssets");

            migrationBuilder.DropColumn(
                name: "NewConditionCode",
                table: "FinanceFixedAssetOperations");

            migrationBuilder.DropColumn(
                name: "PreviousConditionCode",
                table: "FinanceFixedAssetOperations");

            migrationBuilder.DropColumn(
                name: "AccumulatedDepreciationCostCenterId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropColumn(
                name: "AccumulatedDepreciationFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropColumn(
                name: "AccumulatedDepreciationProjectId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropColumn(
                name: "AssetFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropColumn(
                name: "DepreciationExpenseCostCenterId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropColumn(
                name: "DepreciationExpenseFinancialAccountId",
                table: "FinanceAssetSubGroups");

            migrationBuilder.DropColumn(
                name: "DepreciationExpenseProjectId",
                table: "FinanceAssetSubGroups");
        }
    }
}
