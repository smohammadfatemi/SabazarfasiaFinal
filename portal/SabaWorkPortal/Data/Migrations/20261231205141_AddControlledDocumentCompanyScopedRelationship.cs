using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddControlledDocumentCompanyScopedRelationship : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddUniqueConstraint(
                name: "AK_ControlledDocuments_CompanyId_Id",
                table: "ControlledDocuments",
                columns: new[] { "CompanyId", "Id" });

            migrationBuilder.CreateIndex(
                name: "IX_DocumentChangeRequests_CompanyId_ControlledDocumentId",
                table: "DocumentChangeRequests",
                columns: new[] { "CompanyId", "ControlledDocumentId" });

            migrationBuilder.AddForeignKey(
                name: "FK_DocumentChangeRequests_ControlledDocuments_CompanyId_ControlledDocumentId",
                table: "DocumentChangeRequests",
                columns: new[] { "CompanyId", "ControlledDocumentId" },
                principalTable: "ControlledDocuments",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_DocumentChangeRequests_ControlledDocuments_CompanyId_ControlledDocumentId",
                table: "DocumentChangeRequests");

            migrationBuilder.DropIndex(
                name: "IX_DocumentChangeRequests_CompanyId_ControlledDocumentId",
                table: "DocumentChangeRequests");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_ControlledDocuments_CompanyId_Id",
                table: "ControlledDocuments");
        }
    }
}
