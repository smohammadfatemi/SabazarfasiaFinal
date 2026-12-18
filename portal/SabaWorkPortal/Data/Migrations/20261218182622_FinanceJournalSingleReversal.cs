using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceJournalSingleReversal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals",
                columns: new[] { "CompanyId", "ReversalOfJournalId" },
                unique: true,
                filter: "[ReversalOfJournalId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals",
                columns: new[] { "CompanyId", "ReversalOfJournalId" });
        }
    }
}
