using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class PortalModelUpdate48596444915 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_SuggestionAttachments_CompanyId_UploadedAtUtc",
                table: "SuggestionAttachments",
                columns: new[] { "CompanyId", "UploadedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SuggestionAttachments_CompanyId_UploadedAtUtc",
                table: "SuggestionAttachments");
        }
    }
}
