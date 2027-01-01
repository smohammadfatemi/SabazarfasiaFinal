using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCustomsDeclarationLinePackageCount : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "PackageCount",
                table: "ForeignCustomsDeclarationLines",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ForeignCustomsDeclarationLines_Packages",
                table: "ForeignCustomsDeclarationLines",
                sql: "[PackageCount] > 0");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ForeignCustomsDeclarationLines_Packages",
                table: "ForeignCustomsDeclarationLines");

            migrationBuilder.DropColumn(
                name: "PackageCount",
                table: "ForeignCustomsDeclarationLines");
        }
    }
}
