using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddTaxRateAndDepreciationInputs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "TaxRate",
                table: "Projects",
                type: "TEXT",
                precision: 9,
                scale: 6,
                nullable: true);

            migrationBuilder.AlterColumn<decimal>(
                name: "TaxPaid",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: true,
                oldClrType: typeof(decimal),
                oldType: "TEXT",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AddColumn<decimal>(
                name: "DepreciationExpense",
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
                name: "TaxRate",
                table: "Projects");

            migrationBuilder.DropColumn(
                name: "DepreciationExpense",
                table: "Periods");

            migrationBuilder.AlterColumn<decimal>(
                name: "TaxPaid",
                table: "Periods",
                type: "TEXT",
                precision: 18,
                scale: 4,
                nullable: false,
                defaultValue: 0m,
                oldClrType: typeof(decimal),
                oldType: "TEXT",
                oldPrecision: 18,
                oldScale: 4,
                oldNullable: true);
        }
    }
}
