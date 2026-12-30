using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class CrmCustomerProfileExtension_20261230 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrmCustomerProfiles",
                columns: table => new
                {
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    Mobile = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Fax = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Website = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    AddressLine1 = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    AddressLine2 = table.Column<string>(type: "nvarchar(1024)", maxLength: 1024, nullable: false),
                    PostalCode = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Country = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Province = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    City = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Township = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Zone = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    EconomicCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RegistrationCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ManufacturerNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    CeoEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    FinanceEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    SalesEmail = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    WhatsApp = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Telegram = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    LinkedIn = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Facebook = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    Instagram = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    TaxMainTypeCode = table.Column<int>(type: "int", nullable: true),
                    TaxSecondaryTypeCode = table.Column<int>(type: "int", nullable: true),
                    TaxProvinceCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    TaxTownshipCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    TaxCityCode = table.Column<string>(type: "nvarchar(8)", maxLength: 8, nullable: false),
                    TaxValidationCode = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    TaxBranchCode = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmCustomerProfiles", x => new { x.CompanyId, x.CustomerId });
                    table.ForeignKey(
                        name: "FK_CrmCustomerProfiles_CrmCustomers_CompanyId_CustomerId",
                        columns: x => new { x.CompanyId, x.CustomerId },
                        principalTable: "CrmCustomers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrmCustomerProfiles");
        }
    }
}
