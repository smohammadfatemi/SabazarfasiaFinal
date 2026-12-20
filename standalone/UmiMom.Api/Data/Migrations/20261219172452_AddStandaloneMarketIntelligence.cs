using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStandaloneMarketIntelligence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MarketForecasts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    MarketSegment = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    RegionCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    UnitCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    ForecastPeriodNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    SelectedMethod = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    ForecastQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    LowerQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    UpperQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    Mae = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    Rmse = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    Wape = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    Bias = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: false),
                    TrainingObservations = table.Column<int>(type: "INTEGER", nullable: false),
                    BacktestObservations = table.Column<int>(type: "INTEGER", nullable: false),
                    ModelVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    SnapshotHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    IntervalType = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketForecasts", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketPrices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    GradeSpecification = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    GeographyCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    UnitCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    ObservedOn = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ObservedUnitPrice = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    DeliveryTerms = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    PaymentTerms = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    VolumeQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: true),
                    SourceName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    SourceReference = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    RecordedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketPrices", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketSales",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    MarketSegment = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    RegionCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    UnitCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    PeriodNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    SoldQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    CapacityConstrained = table.Column<bool>(type: "INTEGER", nullable: false),
                    DataQualityScore = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                    SourceName = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    SourceReference = table.Column<string>(type: "TEXT", maxLength: 500, nullable: false),
                    ImportedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketSales", x => x.Id);
                    table.CheckConstraint("CK_MarketSales_Period", "[PeriodNumber] >= 1");
                });

            migrationBuilder.CreateIndex(
                name: "IX_MarketForecasts_ProductCode_MarketSegment_RegionCode_UnitCode_ForecastPeriodNumber_CreatedAtUtc",
                table: "MarketForecasts",
                columns: new[] { "ProductCode", "MarketSegment", "RegionCode", "UnitCode", "ForecastPeriodNumber", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MarketPrices_ProductCode_GradeSpecification_GeographyCode_CurrencyCode_UnitCode_DeliveryTerms_PaymentTerms_ObservedOn",
                table: "MarketPrices",
                columns: new[] { "ProductCode", "GradeSpecification", "GeographyCode", "CurrencyCode", "UnitCode", "DeliveryTerms", "PaymentTerms", "ObservedOn" });

            migrationBuilder.CreateIndex(
                name: "IX_MarketSales_ProductCode_MarketSegment_RegionCode_UnitCode_PeriodNumber",
                table: "MarketSales",
                columns: new[] { "ProductCode", "MarketSegment", "RegionCode", "UnitCode", "PeriodNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MarketForecasts");

            migrationBuilder.DropTable(
                name: "MarketPrices");

            migrationBuilder.DropTable(
                name: "MarketSales");
        }
    }
}
