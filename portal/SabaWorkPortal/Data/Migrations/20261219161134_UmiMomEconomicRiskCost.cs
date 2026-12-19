using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomEconomicRiskCost : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UmiMomOrderEvaluations_NonNegativeInputs",
                table: "UmiMomOrderEvaluations");

            migrationBuilder.AddColumn<decimal>(
                name: "ExpectedRiskLoss",
                table: "UmiMomOrderEvaluations",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "IncrementalFinanceCost",
                table: "UmiMomOrderEvaluations",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UmiMomOrderEvaluations_NonNegativeInputs",
                table: "UmiMomOrderEvaluations",
                sql: "[Revenue] >= 0 AND [VariableMaterialCost] >= 0 AND [VariableLaborCost] >= 0 AND [VariableEnergyCost] >= 0 AND [OtherVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [IncrementalFinanceCost] >= 0 AND [ExpectedRiskLoss] >= 0 AND [SharedOverheadDisclosure] >= 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UmiMomOrderEvaluations_NonNegativeInputs",
                table: "UmiMomOrderEvaluations");

            migrationBuilder.DropColumn(
                name: "ExpectedRiskLoss",
                table: "UmiMomOrderEvaluations");

            migrationBuilder.DropColumn(
                name: "IncrementalFinanceCost",
                table: "UmiMomOrderEvaluations");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UmiMomOrderEvaluations_NonNegativeInputs",
                table: "UmiMomOrderEvaluations",
                sql: "[Revenue] >= 0 AND [VariableMaterialCost] >= 0 AND [VariableLaborCost] >= 0 AND [VariableEnergyCost] >= 0 AND [OtherVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [SharedOverheadDisclosure] >= 0");
        }
    }
}
