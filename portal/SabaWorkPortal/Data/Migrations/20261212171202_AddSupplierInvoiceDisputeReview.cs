using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSupplierInvoiceDisputeReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber",
                table: "SupplierInvoices");

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAtUtc",
                table: "SupplierInvoices",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectedByUserId",
                table: "SupplierInvoices",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "SupplierInvoices",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber",
                table: "SupplierInvoices",
                columns: new[] { "CompanyId", "SupplierId", "SupplierInvoiceNumber" },
                unique: true,
                filter: "[Status] <> 4");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber",
                table: "SupplierInvoices");

            migrationBuilder.DropColumn(
                name: "RejectedAtUtc",
                table: "SupplierInvoices");

            migrationBuilder.DropColumn(
                name: "RejectedByUserId",
                table: "SupplierInvoices");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "SupplierInvoices");

            migrationBuilder.CreateIndex(
                name: "IX_SupplierInvoices_CompanyId_SupplierId_SupplierInvoiceNumber",
                table: "SupplierInvoices",
                columns: new[] { "CompanyId", "SupplierId", "SupplierInvoiceNumber" },
                unique: true);
        }
    }
}
