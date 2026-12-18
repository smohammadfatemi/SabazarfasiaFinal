using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceDetailSourceIdentity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "SourceDetailAccountId",
                table: "FinanceDetailAccounts",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "SourceFiscalPeriodId",
                table: "FinanceDetailAccounts",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SourceDetailAccountId",
                table: "FinanceDetailAccounts");

            migrationBuilder.DropColumn(
                name: "SourceFiscalPeriodId",
                table: "FinanceDetailAccounts");
        }
    }
}
