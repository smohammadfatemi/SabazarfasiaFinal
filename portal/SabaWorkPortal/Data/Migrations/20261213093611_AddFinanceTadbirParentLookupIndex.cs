using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceTadbirParentLookupIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_ParentSourceKey",
                table: "FinanceTadbirImportRows",
                columns: new[] { "CompanyId", "BatchId", "SourceTable", "ParentSourceKey" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_FinanceTadbirImportRows_CompanyId_BatchId_SourceTable_ParentSourceKey",
                table: "FinanceTadbirImportRows");
        }
    }
}
