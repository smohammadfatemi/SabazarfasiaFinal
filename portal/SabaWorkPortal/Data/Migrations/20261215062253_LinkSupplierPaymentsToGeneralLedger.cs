using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    [DbContext(typeof(PortalDbContext))]
    [Migration("20261215062253_LinkSupplierPaymentsToGeneralLedger")]
    public partial class LinkSupplierPaymentsToGeneralLedger : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BankAccountId",
                table: "SupplierPayments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FinanceJournalId",
                table: "SupplierPayments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FinanceJournalId",
                table: "SupplierInvoices",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_CompanyId_FinanceJournalId",
                table: "SupplierInvoices",
                columns: new[] { "CompanyId", "FinanceJournalId" },
                unique: true,
                filter: "[FinanceJournalId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_CompanyId_BankAccountId",
                table: "SupplierPayments",
                columns: new[] { "CompanyId", "BankAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_SupplierPayments_CompanyId_FinanceJournalId",
                table: "SupplierPayments",
                columns: new[] { "CompanyId", "FinanceJournalId" },
                unique: true,
                filter: "[FinanceJournalId] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierInvoices_FinanceJournals_CompanyId_FinanceJournalId",
                table: "SupplierInvoices",
                columns: new[] { "CompanyId", "FinanceJournalId" },
                principalTable: "FinanceJournals",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_FinanceBankAccounts_CompanyId_BankAccountId",
                table: "SupplierPayments",
                columns: new[] { "CompanyId", "BankAccountId" },
                principalTable: "FinanceBankAccounts",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_SupplierPayments_FinanceJournals_CompanyId_FinanceJournalId",
                table: "SupplierPayments",
                columns: new[] { "CompanyId", "FinanceJournalId" },
                principalTable: "FinanceJournals",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_SupplierInvoices_FinanceJournals_CompanyId_FinanceJournalId",
                table: "SupplierInvoices");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_FinanceBankAccounts_CompanyId_BankAccountId",
                table: "SupplierPayments");

            migrationBuilder.DropForeignKey(
                name: "FK_SupplierPayments_FinanceJournals_CompanyId_FinanceJournalId",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_SupplierInvoices_CompanyId_FinanceJournalId",
                table: "SupplierInvoices");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_CompanyId_BankAccountId",
                table: "SupplierPayments");

            migrationBuilder.DropIndex(
                name: "IX_SupplierPayments_CompanyId_FinanceJournalId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "BankAccountId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "FinanceJournalId",
                table: "SupplierPayments");

            migrationBuilder.DropColumn(
                name: "FinanceJournalId",
                table: "SupplierInvoices");
        }
    }
}
