using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVoipExtensionToMemberships : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VoipExtension",
                table: "CompanyMemberships",
                type: "nvarchar(32)",
                maxLength: 32,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_CompanyMemberships_CompanyId_VoipExtension",
                table: "CompanyMemberships",
                columns: new[] { "CompanyId", "VoipExtension" },
                unique: true,
                filter: "[VoipExtension] IS NOT NULL");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMemberships_CompanyId",
                table: "CompanyMemberships");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_CompanyMemberships_CompanyId",
                table: "CompanyMemberships",
                column: "CompanyId");

            migrationBuilder.DropIndex(
                name: "IX_CompanyMemberships_CompanyId_VoipExtension",
                table: "CompanyMemberships");

            migrationBuilder.DropColumn(
                name: "VoipExtension",
                table: "CompanyMemberships");
        }
    }
}
