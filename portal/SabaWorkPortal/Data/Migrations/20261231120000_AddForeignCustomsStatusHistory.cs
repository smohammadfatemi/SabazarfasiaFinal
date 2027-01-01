using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261231120000_AddForeignCustomsStatusHistory")]
public sealed class AddForeignCustomsStatusHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ForeignCustomsStatusEvents",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ForeignCustomsDeclarationId = table.Column<int>(type: "int", nullable: false),
                FromStatus = table.Column<int>(type: "int", nullable: false),
                ToStatus = table.Column<int>(type: "int", nullable: false),
                Note = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignCustomsStatusEvents", x => x.Id);
                table.ForeignKey(
                    name: "FK_ForeignCustomsStatusEvents_ForeignCustomsDeclarations_CompanyId_ForeignCustomsDeclarationId",
                    columns: x => new { x.CompanyId, x.ForeignCustomsDeclarationId },
                    principalTable: "ForeignCustomsDeclarations",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_ForeignCustomsStatusEvents_FromStatus", "[FromStatus] BETWEEN 0 AND 5");
                table.CheckConstraint("CK_ForeignCustomsStatusEvents_ToStatus", "[ToStatus] BETWEEN 0 AND 5");
            });
        migrationBuilder.CreateIndex(
            name: "IX_ForeignCustomsStatusEvents_CompanyId_ForeignCustomsDeclarationId_ChangedAtUtc",
            table: "ForeignCustomsStatusEvents",
            columns: new[] { "CompanyId", "ForeignCustomsDeclarationId", "ChangedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
        => migrationBuilder.DropTable(name: "ForeignCustomsStatusEvents");
}
