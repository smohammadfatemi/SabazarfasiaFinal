using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261202100000_AddCrmPriceRequests")]
public partial class AddCrmPriceRequests : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CrmPriceRequests",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                TrackingCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                CustomerId = table.Column<int>(type: "int", nullable: false),
                OwnerUserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Subject = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                Description = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                QuotedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ValidUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                InternalNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CrmPriceRequests", x => x.Id);
                table.UniqueConstraint("AK_CrmPriceRequests_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey(
                    name: "FK_CrmPriceRequests_CrmCustomers_CompanyId_CustomerId",
                    columns: x => new { x.CompanyId, x.CustomerId },
                    principalTable: "CrmCustomers",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
            });
        migrationBuilder.CreateIndex(name: "IX_CrmPriceRequests_CompanyId_TrackingCode", table: "CrmPriceRequests", columns: new[] { "CompanyId", "TrackingCode" }, unique: true);
        migrationBuilder.CreateIndex(name: "IX_CrmPriceRequests_CompanyId_CustomerId_RequestedAtUtc", table: "CrmPriceRequests", columns: new[] { "CompanyId", "CustomerId", "RequestedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.DropTable(name: "CrmPriceRequests");
}
