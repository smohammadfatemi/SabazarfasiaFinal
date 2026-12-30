using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class CrmContactCustomerLinkPrimaryIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_CustomerId_ContactId",
                table: "CrmContactCustomerLinks");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_ContactId",
                table: "CrmContactCustomerLinks",
                columns: new[] { "CompanyId", "ContactId" },
                unique: true,
                filter: "[IsPrimary] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_CustomerId",
                table: "CrmContactCustomerLinks",
                columns: new[] { "CompanyId", "CustomerId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_ContactId",
                table: "CrmContactCustomerLinks");

            migrationBuilder.DropIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_CustomerId",
                table: "CrmContactCustomerLinks");

            migrationBuilder.CreateIndex(
                name: "IX_CrmContactCustomerLinks_CompanyId_CustomerId_ContactId",
                table: "CrmContactCustomerLinks",
                columns: new[] { "CompanyId", "CustomerId", "ContactId" },
                unique: true);
        }
    }
}
