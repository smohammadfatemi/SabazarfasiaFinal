using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomForecastAuditMetrics : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "BacktestObservationCount",
                table: "UmiMomMarketIntelligenceRecords",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ForecastBias",
                table: "UmiMomMarketIntelligenceRecords",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ForecastMae",
                table: "UmiMomMarketIntelligenceRecords",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ForecastRmse",
                table: "UmiMomMarketIntelligenceRecords",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ForecastWape",
                table: "UmiMomMarketIntelligenceRecords",
                type: "decimal(18,6)",
                precision: 18,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TrainingDataSnapshotHash",
                table: "UmiMomMarketIntelligenceRecords",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TrainingObservationCount",
                table: "UmiMomMarketIntelligenceRecords",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BacktestObservationCount",
                table: "UmiMomMarketIntelligenceRecords");

            migrationBuilder.DropColumn(
                name: "ForecastBias",
                table: "UmiMomMarketIntelligenceRecords");

            migrationBuilder.DropColumn(
                name: "ForecastMae",
                table: "UmiMomMarketIntelligenceRecords");

            migrationBuilder.DropColumn(
                name: "ForecastRmse",
                table: "UmiMomMarketIntelligenceRecords");

            migrationBuilder.DropColumn(
                name: "ForecastWape",
                table: "UmiMomMarketIntelligenceRecords");

            migrationBuilder.DropColumn(
                name: "TrainingDataSnapshotHash",
                table: "UmiMomMarketIntelligenceRecords");

            migrationBuilder.DropColumn(
                name: "TrainingObservationCount",
                table: "UmiMomMarketIntelligenceRecords");
        }
    }
}
