using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class CrmContactCustomerLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "CustomerId",
                table: "CrmContacts",
                type: "int",
                nullable: true,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateTable(
                name: "CrmContactCustomerLinks",
                columns: table => new
                {
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ContactId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    IsPrimary = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmContactCustomerLinks", x => new { x.CompanyId, x.ContactId, x.CustomerId });
                    table.ForeignKey(
                        name: "FK_CrmContactCustomerLinks_CrmContacts_CompanyId_ContactId",
                        columns: x => new { x.CompanyId, x.ContactId },
                        principalTable: "CrmContacts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CrmContactCustomerLinks_CrmCustomers_CompanyId_CustomerId",
                        columns: x => new { x.CompanyId, x.CustomerId },
                        principalTable: "CrmCustomers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_CustomerId_ContactId",
                table: "CrmContactCustomerLinks",
                columns: new[] { "CompanyId", "CustomerId", "ContactId" },
                unique: true);

            migrationBuilder.Sql(
                "INSERT INTO dbo.CrmContactCustomerLinks (CompanyId, ContactId, CustomerId, IsPrimary, CreatedByUserId, CreatedAtUtc) " +
                "SELECT CompanyId, Id, CustomerId, IsPrimary, N'migration', SYSUTCDATETIME() " +
                "FROM dbo.CrmContacts WHERE CustomerId IS NOT NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "IF EXISTS (SELECT 1 FROM dbo.CrmContacts WHERE CustomerId IS NULL) " +
                "THROW 51000, 'Cannot revert nullable CRM contact customer links while standalone contacts exist.', 1;");
            migrationBuilder.DropTable(
                name: "CrmContactCustomerLinks");

            migrationBuilder.AlterColumn<int>(
                name: "CustomerId",
                table: "CrmContacts",
                type: "int",
                nullable: false,
                defaultValue: 0,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);
        }
    }
}
