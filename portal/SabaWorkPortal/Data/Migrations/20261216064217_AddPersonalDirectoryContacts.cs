using System;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    [DbContext(typeof(PortalDbContext))]
    [Migration("20261216064217_AddPersonalDirectoryContacts")]
    public partial class AddPersonalDirectoryContacts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PersonalDirectoryContacts",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    FullName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Organization = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Department = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    Position = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    WorkPhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    MobilePhone = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(254)", maxLength: 254, nullable: true),
                    Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table => table.PrimaryKey("PK_PersonalDirectoryContacts", x => x.Id));

            migrationBuilder.CreateIndex(
                name: "IX_PersonalDirectoryContacts_CompanyId_OwnerUserId_FullName",
                table: "PersonalDirectoryContacts",
                columns: new[] { "CompanyId", "OwnerUserId", "FullName" });
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "PersonalDirectoryContacts");
        }
    }
}