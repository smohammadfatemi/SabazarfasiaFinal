using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class FinanceJournalProjectAndReversalLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals",
                columns: new[] { "CompanyId", "ReversalOfJournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceJournalLines_CompanyId_ProjectId",
                table: "FinanceJournalLines",
                columns: new[] { "CompanyId", "ProjectId" });

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceJournalLines_Projects_CompanyId_ProjectId",
                table: "FinanceJournalLines",
                columns: new[] { "CompanyId", "ProjectId" },
                principalTable: "Projects",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_FinanceJournals_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals",
                columns: new[] { "CompanyId", "ReversalOfJournalId" },
                principalTable: "FinanceJournals",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_FinanceJournalLines_Projects_CompanyId_ProjectId",
                table: "FinanceJournalLines");

            migrationBuilder.DropForeignKey(
                name: "FK_FinanceJournals_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals");

            migrationBuilder.DropIndex(
                name: "IX_FinanceJournals_CompanyId_ReversalOfJournalId",
                table: "FinanceJournals");

            migrationBuilder.DropIndex(
                name: "IX_FinanceJournalLines_CompanyId_ProjectId",
                table: "FinanceJournalLines");
        }
    }
}
