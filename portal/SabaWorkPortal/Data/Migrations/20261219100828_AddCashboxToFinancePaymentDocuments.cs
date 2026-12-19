using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCashboxToFinancePaymentDocuments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "CashboxId",
                table: "FinancePaymentDocuments",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinancePaymentDocuments_CompanyId_CashboxId",
                table: "FinancePaymentDocuments",
                columns: new[] { "CompanyId", "CashboxId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FinancePaymentDocuments_FinanceCashboxes_CompanyId_CashboxId",
                table: "FinancePaymentDocuments",
                columns: new[] { "CompanyId", "CashboxId" },
                principalTable: "FinanceCashboxes",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinancePaymentDocuments_FinanceCashboxes_CompanyId_CashboxId",
                table: "FinancePaymentDocuments");

            migrationBuilder.DropIndex(
                name: "IX_FinancePaymentDocuments_CompanyId_CashboxId",
                table: "FinancePaymentDocuments");

            migrationBuilder.DropColumn(
                name: "CashboxId",
                table: "FinancePaymentDocuments");
        }
    }
}
