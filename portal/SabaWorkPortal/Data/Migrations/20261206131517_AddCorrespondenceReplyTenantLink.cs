using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCorrespondenceReplyTenantLink : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeCorrespondences_CompanyId_ParentCorrespondenceId",
                table: "AdministrativeCorrespondences",
                columns: new[] { "CompanyId", "ParentCorrespondenceId" });

            migrationBuilder.AddForeignKey(
                name: "FK_AdministrativeCorrespondences_AdministrativeCorrespondences_CompanyId_ParentCorrespondenceId",
                table: "AdministrativeCorrespondences",
                columns: new[] { "CompanyId", "ParentCorrespondenceId" },
                principalTable: "AdministrativeCorrespondences",
                principalColumns: new[] { "CompanyId", "Id" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_AdministrativeCorrespondences_AdministrativeCorrespondences_CompanyId_ParentCorrespondenceId",
                table: "AdministrativeCorrespondences");

            migrationBuilder.DropIndex(
                name: "IX_AdministrativeCorrespondences_CompanyId_ParentCorrespondenceId",
                table: "AdministrativeCorrespondences");
        }
    }
}
