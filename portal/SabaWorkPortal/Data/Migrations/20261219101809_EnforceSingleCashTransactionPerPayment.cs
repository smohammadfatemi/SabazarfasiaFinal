using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class EnforceSingleCashTransactionPerPayment : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FinanceCashTransactions_CompanyId_PaymentDocumentId",
                table: "FinanceCashTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_PaymentDocumentId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "PaymentDocumentId" },
                unique: true,
                filter: "[PaymentDocumentId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FinanceCashTransactions_CompanyId_PaymentDocumentId",
                table: "FinanceCashTransactions");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_PaymentDocumentId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "PaymentDocumentId" });
        }
    }
}
