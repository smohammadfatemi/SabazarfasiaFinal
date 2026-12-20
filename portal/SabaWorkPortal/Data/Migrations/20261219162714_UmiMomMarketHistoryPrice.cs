using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomMarketHistoryPrice : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UmiMomPriceObservations",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    GradeSpecification = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    GeographyCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    ObservedOn = table.Column<DateOnly>(type: "date", nullable: false),
                    ObservedUnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DeliveryTerms = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PaymentTerms = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    VolumeQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    UnitCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RecordedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomPriceObservations", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomPriceObservations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomPriceObservations_Valid", "[ObservedUnitPrice] > 0 AND ([VolumeQuantity] IS NULL OR [VolumeQuantity] > 0)");
                });

            migrationBuilder.CreateTable(
                name: "UmiMomSalesHistoryRecords",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    MarketSegment = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    UnitCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    SoldQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    WasCapacityConstrained = table.Column<bool>(type: "bit", nullable: false),
                    DataQualityScore = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    NetUnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ImportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomSalesHistoryRecords", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomSalesHistoryRecords_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomSalesHistory_Valid", "[SoldQuantity] >= 0 AND ([NetUnitPrice] IS NULL OR [NetUnitPrice] >= 0) AND [DataQualityScore] BETWEEN 0 AND 1 AND [PeriodEnd] >= [PeriodStart]");
                });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomPriceObservations_CompanyId_ProductCode_GradeSpecification_GeographyCode_CurrencyCode_ObservedOn",
                table: "UmiMomPriceObservations",
                columns: new[] { "CompanyId", "ProductCode", "GradeSpecification", "GeographyCode", "CurrencyCode", "ObservedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomSalesHistoryRecords_CompanyId_ProductCode_MarketSegment_RegionCode_PeriodStart",
                table: "UmiMomSalesHistoryRecords",
                columns: new[] { "CompanyId", "ProductCode", "MarketSegment", "RegionCode", "PeriodStart" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UmiMomPriceObservations");

            migrationBuilder.DropTable(
                name: "UmiMomSalesHistoryRecords");
        }
    }
}
