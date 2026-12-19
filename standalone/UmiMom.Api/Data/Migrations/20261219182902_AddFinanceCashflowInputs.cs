using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceCashflowInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "FinanceRatePerPeriod",
                table: "Projects",
                type: "TEXT",
                precision: 18,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReinvestmentRatePerPeriod",
                table: "Projects",
                type: "TEXT",
                precision: 18,
                scale: 8,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "DebtDrawdown",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "InterestExpense",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "MaintenanceCapitalExpenditure",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrincipalRepayment",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SalvageValue",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FinanceRatePerPeriod",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "ReinvestmentRatePerPeriod",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "DebtDrawdown",
                table: "Periods");

            migrationBuilder.DropColumn(
                name: "InterestExpense",
                table: "Periods");

            migrationBuilder.DropColumn(
                name: "MaintenanceCapitalExpenditure",
                table: "Periods");

            migrationBuilder.DropColumn(
                name: "PrincipalRepayment",
                table: "Periods");

            migrationBuilder.DropColumn(
                name: "SalvageValue",
                table: "Periods");
        }
    }
}
