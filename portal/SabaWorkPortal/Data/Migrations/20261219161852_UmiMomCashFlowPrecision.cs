using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomCashFlowPrecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UmiMomCashFlowProjections_Period",
                table: "UmiMomCashFlowProjections");

            migrationBuilder.AlterColumn<decimal>(
                name: "ProbabilisticInflows",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "Outflows",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "OpeningCash",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountedNetCashFlow",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountRate",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,8)",
                precision: 18,
                scale: 8,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "ClosingCash",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "CertainInflows",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,4)",
                precision: 18,
                scale: 4,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_UmiMomCashFlowProjections_Period",
                table: "UmiMomCashFlowProjections",
                sql: "[PeriodNumber] >= 1 AND [CertainInflows] >= 0 AND [ProbabilisticInflows] >= 0 AND [Outflows] >= 0 AND [DiscountRate] > -1");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_UmiMomCashFlowProjections_Period",
                table: "UmiMomCashFlowProjections");

            migrationBuilder.AlterColumn<decimal>(
                name: "ProbabilisticInflows",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "Outflows",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "OpeningCash",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountedNetCashFlow",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "DiscountRate",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,8)",
                oldPrecision: 18,
                oldScale: 8);

            migrationBuilder.AlterColumn<decimal>(
                name: "ClosingCash",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AlterColumn<decimal>(
                name: "CertainInflows",
                table: "UmiMomCashFlowProjections",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,4)",
                oldPrecision: 18,
                oldScale: 4);

            migrationBuilder.AddCheckConstraint(
                name: "CK_UmiMomCashFlowProjections_Period",
                table: "UmiMomCashFlowProjections",
                sql: "[PeriodNumber] >= 0");
        }
    }
}
