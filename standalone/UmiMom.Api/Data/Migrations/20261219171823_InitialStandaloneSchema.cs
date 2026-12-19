using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialStandaloneSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "OrderEconomicCases",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    Quantity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    NetUnitPrice = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    VariableUnitCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    IncrementalFixedCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    OpportunityCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    FinancingCost = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    ExpectedRiskLoss = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    TargetProfit = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    WorkingCapitalNeed = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    AvailableLiquidity = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    BottleneckHoursRequired = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    BottleneckHoursAvailable = table.Column<decimal>(type: "TEXT", precision: 20, scale: 4, nullable: false),
                    CapacityFeasible = table.Column<bool>(type: "INTEGER", nullable: true),
                    DeliveryFeasible = table.Column<bool>(type: "INTEGER", nullable: true),
                    HardBlocker = table.Column<bool>(type: "INTEGER", nullable: true),
                    AssumptionsJson = table.Column<string>(type: "TEXT", maxLength: 8000, nullable: false),
                    ModelVersion = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    SourceSnapshotHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrderEconomicCases", x => x.Id);
                    table.CheckConstraint("CK_OrderEconomicCases_NonNegative", "[Quantity] > 0 AND [NetUnitPrice] >= 0 AND [VariableUnitCost] >= 0 AND [IncrementalFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [FinancingCost] >= 0 AND [ExpectedRiskLoss] >= 0 AND [TargetProfit] >= 0 AND [WorkingCapitalNeed] >= 0 AND [AvailableLiquidity] >= 0 AND [BottleneckHoursRequired] > 0 AND [BottleneckHoursAvailable] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "Projects",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "TEXT", maxLength: 180, nullable: false),
                    CurrencyCode = table.Column<string>(type: "TEXT", maxLength: 3, nullable: false),
                    Version = table.Column<int>(type: "INTEGER", nullable: false),
                    HorizonPeriods = table.Column<int>(type: "INTEGER", nullable: false),
                    DiscountRatePerPeriod = table.Column<decimal>(type: "TEXT", precision: 18, scale: 8, nullable: false),
                    CvarConfidence = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false),
                    OpeningAvailableCash = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    AssumptionsJson = table.Column<string>(type: "TEXT", maxLength: 8000, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Projects", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Scenarios",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ProjectId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Code = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    Probability = table.Column<decimal>(type: "TEXT", precision: 9, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Scenarios", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Scenarios_Projects_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Projects",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "Periods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ScenarioId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PeriodNumber = table.Column<int>(type: "INTEGER", nullable: false),
                    Revenue = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    VariableOperatingCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    FixedOperatingCost = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    CapitalExpenditure = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    TaxPaid = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    ChangeInWorkingCapital = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false),
                    OtherNetCashFlow = table.Column<decimal>(type: "TEXT", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Periods", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Periods_Scenarios_ScenarioId",
                        column: x => x.ScenarioId,
                        principalTable: "Scenarios",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_OrderEconomicCases_Code_Version",
                table: "OrderEconomicCases",
                columns: new[] { "Code", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Periods_ScenarioId_PeriodNumber",
                table: "Periods",
                columns: new[] { "ScenarioId", "PeriodNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Projects_Code_Version",
                table: "Projects",
                columns: new[] { "Code", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Scenarios_ProjectId_Code",
                table: "Scenarios",
                columns: new[] { "ProjectId", "Code" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "OrderEconomicCases");

            migrationBuilder.DropTable(
                name: "Periods");

            migrationBuilder.DropTable(
                name: "Scenarios");

            migrationBuilder.DropTable(
                name: "Projects");
        }
    }
}
