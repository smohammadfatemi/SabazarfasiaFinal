using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomInvestmentFeasibilityCases : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UmiMomInvestmentCases",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    CaseCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Version = table.Column<int>(type: "int", nullable: false),
                    HorizonPeriods = table.Column<int>(type: "int", nullable: false),
                    DiscountRatePerPeriod = table.Column<decimal>(type: "decimal(18,8)", precision: 18, scale: 8, nullable: false),
                    OpeningAvailableCash = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CvarConfidence = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    AssumptionsJson = table.Column<string>(type: "nvarchar(max)", maxLength: 8000, nullable: false),
                    SourceSnapshotHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomInvestmentCases", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomInvestmentCases_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomInvestmentCases_Ranges", "[Version] >= 1 AND [HorizonPeriods] >= 2 AND [DiscountRatePerPeriod] > -1 AND [CvarConfidence] > 0 AND [CvarConfidence] < 1 AND [OpeningAvailableCash] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "UmiMomInvestmentScenarios",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InvestmentCaseId = table.Column<int>(type: "int", nullable: false),
                    ScenarioCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ScenarioName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Probability = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomInvestmentScenarios", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomInvestmentScenarios_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomInvestmentScenarios_Probability", "[Probability] > 0 AND [Probability] <= 1");
                    table.ForeignKey(
                        name: "FK_UmiMomInvestmentScenarios_UmiMomInvestmentCases_CompanyId_InvestmentCaseId",
                        columns: x => new { x.CompanyId, x.InvestmentCaseId },
                        principalTable: "UmiMomInvestmentCases",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "UmiMomInvestmentPeriods",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ScenarioId = table.Column<long>(type: "bigint", nullable: false),
                    PeriodNumber = table.Column<int>(type: "int", nullable: false),
                    Revenue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VariableOperatingCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    FixedOperatingCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    CapitalExpenditure = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TaxPaid = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ChangeInWorkingCapital = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherNetCashFlow = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomInvestmentPeriods", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomInvestmentPeriods_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomInvestmentPeriods_NonNegativeDrivers", "[PeriodNumber] >= 1 AND [Revenue] >= 0 AND [VariableOperatingCost] >= 0 AND [FixedOperatingCost] >= 0 AND [CapitalExpenditure] >= 0 AND [TaxPaid] >= 0");
                    table.ForeignKey(
                        name: "FK_UmiMomInvestmentPeriods_UmiMomInvestmentScenarios_CompanyId_ScenarioId",
                        columns: x => new { x.CompanyId, x.ScenarioId },
                        principalTable: "UmiMomInvestmentScenarios",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomInvestmentCases_CompanyId_CaseCode_Version",
                table: "UmiMomInvestmentCases",
                columns: new[] { "CompanyId", "CaseCode", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomInvestmentPeriods_CompanyId_ScenarioId_PeriodNumber",
                table: "UmiMomInvestmentPeriods",
                columns: new[] { "CompanyId", "ScenarioId", "PeriodNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomInvestmentScenarios_CompanyId_InvestmentCaseId_ScenarioCode",
                table: "UmiMomInvestmentScenarios",
                columns: new[] { "CompanyId", "InvestmentCaseId", "ScenarioCode" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UmiMomInvestmentPeriods");

            migrationBuilder.DropTable(
                name: "UmiMomInvestmentScenarios");

            migrationBuilder.DropTable(
                name: "UmiMomInvestmentCases");
        }
    }
}
