using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStandaloneMarketOpportunityScoring : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MarketOpportunities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    ProductCode = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    MarketSegment = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    RegionCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    UnitCode = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    ExpectedQuantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    ExpectedNetUnitPrice = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    VariableUnitCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    IncrementalCostIfWon = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    AcquisitionCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    WinProbability = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    WinProbabilityHorizonDays = table.Column<int>(type: "INTEGER", nullable: true),
                    ProbabilityCalibrationStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    ProbabilityModelVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true),
                    CapacityStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    RiskScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    UrgencyScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    DataQualityScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    HardBlocker = table.Column<bool>(type: "INTEGER", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketOpportunities", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "MarketOpportunityScores",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    OpportunityId = table.Column<Guid>(type: "TEXT", nullable: false),
                    OpportunityVersion = table.Column<int>(type: "INTEGER", nullable: false),
                    ScoredAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ScoringVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    WinProbability = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    WinProbabilityHorizonDays = table.Column<int>(type: "INTEGER", nullable: true),
                    ExpectedContribution = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    ExpectedValue = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    ActionPriorityScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    CapacityStatus = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    RiskScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    UrgencyScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    DataQualityScore = table.Column<decimal>(type: "TEXT", precision: 20, scale: 6, nullable: true),
                    RecommendedAction = table.Column<string>(type: "TEXT", maxLength: 30, nullable: false),
                    ReasonsJson = table.Column<string>(type: "TEXT", nullable: false),
                    FeatureSnapshotJson = table.Column<string>(type: "TEXT", nullable: false),
                    SnapshotHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    ProbabilityModelVersion = table.Column<string>(type: "TEXT", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MarketOpportunityScores", x => x.Id);
                    table.ForeignKey(
                        name: "FK_MarketOpportunityScores_MarketOpportunities_OpportunityId",
                        column: x => x.OpportunityId,
                        principalTable: "MarketOpportunities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MarketOpportunities_Code_Version",
                table: "MarketOpportunities",
                columns: new[] { "Code", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MarketOpportunityScores_OpportunityId_ScoredAtUtc",
                table: "MarketOpportunityScores",
                columns: new[] { "OpportunityId", "ScoredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MarketOpportunityScores");

            migrationBuilder.DropTable(
                name: "MarketOpportunities");
        }
    }
}
