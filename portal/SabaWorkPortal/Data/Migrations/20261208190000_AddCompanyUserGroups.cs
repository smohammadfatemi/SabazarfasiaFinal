using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261208190000_AddCompanyUserGroups")]
public sealed class AddCompanyUserGroups : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CompanyUserGroups",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                GroupType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                ManagerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_CompanyUserGroups", x => x.Id));

        migrationBuilder.CreateTable(
            name: "CompanyUserGroupMembers",
            columns: table => new
            {
                CompanyId = table.Column<int>(type: "int", nullable: false),
                GroupId = table.Column<int>(type: "int", nullable: false),
                UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                AssignedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                AssignedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CompanyUserGroupMembers", x => new { x.CompanyId, x.GroupId, x.UserId });
                table.ForeignKey(
                    name: "FK_CompanyUserGroupMembers_CompanyUserGroups_CompanyId_GroupId",
                    columns: x => new { x.CompanyId, x.GroupId },
                    principalTable: "CompanyUserGroups",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.AddUniqueConstraint(
            name: "AK_CompanyUserGroups_CompanyId_Id",
            table: "CompanyUserGroups",
            columns: new[] { "CompanyId", "Id" });
        migrationBuilder.CreateIndex(
            name: "IX_CompanyUserGroups_CompanyId_Code",
            table: "CompanyUserGroups",
            columns: new[] { "CompanyId", "Code" },
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_CompanyUserGroups_CompanyId_ManagerUserId",
            table: "CompanyUserGroups",
            columns: new[] { "CompanyId", "ManagerUserId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "CompanyUserGroupMembers");
        migrationBuilder.DropTable(name: "CompanyUserGroups");
    }
}
