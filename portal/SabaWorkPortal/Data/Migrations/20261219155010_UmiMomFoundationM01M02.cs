using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomFoundationM01M02 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "UmiMomDecisionApprovals",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SubjectType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    SubjectId = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<int>(type: "int", nullable: false),
                    ApproverUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ApproverRole = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Reason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomDecisionApprovals", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomDecisionApprovals_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "UmiMomMarketIntelligenceRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProductCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ProductName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    MarketSegment = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    RegionCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    UnitCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ScenarioCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    PriceBasis = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    ForecastQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    LowerQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UpperQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ExpectedNetPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    DataQualityScore = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    ValidUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    SourceName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    SourceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ConfidenceLevel = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: true),
                    ObservedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomMarketIntelligenceRecords", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomMarketIntelligenceRecords_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomMarketIntelligence_ForecastBand", "[LowerQuantity] >= 0 AND [ForecastQuantity] >= [LowerQuantity] AND [UpperQuantity] >= [ForecastQuantity] AND [PeriodEnd] >= [PeriodStart] AND [DataQualityScore] BETWEEN 0 AND 1 AND [ScenarioCode] IN ('BASE', 'LOW', 'HIGH', 'STRESS')");
                });

            migrationBuilder.CreateTable(
                name: "UmiMomOrderEvaluations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SalesOrderId = table.Column<int>(type: "int", nullable: true),
                    CrmOpportunityId = table.Column<int>(type: "int", nullable: true),
                    EvaluationCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    Revenue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VariableMaterialCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VariableLaborCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    VariableEnergyCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherVariableCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AttributableFixedCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OpportunityCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    SharedOverheadDisclosure = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    ContributionMargin = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    IncrementalNetValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BreakEvenQuantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    MarginOfSafetyPercent = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    NetPresentValue = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    PeakCashDeficit = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    WorkingCapitalNeed = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    AssumptionsJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EvaluatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomOrderEvaluations", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomOrderEvaluations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomOrderEvaluations_NonNegativeInputs", "[Revenue] >= 0 AND [VariableMaterialCost] >= 0 AND [VariableLaborCost] >= 0 AND [VariableEnergyCost] >= 0 AND [OtherVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0 AND [SharedOverheadDisclosure] >= 0");
                    table.ForeignKey(
                        name: "FK_UmiMomOrderEvaluations_CrmOpportunities_CompanyId_CrmOpportunityId",
                        columns: x => new { x.CompanyId, x.CrmOpportunityId },
                        principalTable: "CrmOpportunities",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UmiMomOrderEvaluations_SalesOrders_CompanyId_SalesOrderId",
                        columns: x => new { x.CompanyId, x.SalesOrderId },
                        principalTable: "SalesOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UmiMomOpportunityAssessments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    CrmOpportunityId = table.Column<int>(type: "int", nullable: false),
                    MarketIntelligenceId = table.Column<int>(type: "int", nullable: true),
                    WinProbability = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                    ExpectedRevenue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    IncrementalVariableCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    AttributableFixedCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OpportunityCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ExpectedValue = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ActionPriorityScore = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    GateStatus = table.Column<int>(type: "int", nullable: false),
                    GateReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    FeatureSnapshotJson = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ModelVersion = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    AssessedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssessedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomOpportunityAssessments", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomOpportunityAssessments_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomOpportunityAssessments_Ranges", "[WinProbability] BETWEEN 0 AND 1 AND [ActionPriorityScore] BETWEEN 0 AND 100 AND [ExpectedRevenue] >= 0 AND [IncrementalVariableCost] >= 0 AND [AttributableFixedCost] >= 0 AND [OpportunityCost] >= 0");
                    table.ForeignKey(
                        name: "FK_UmiMomOpportunityAssessments_CrmOpportunities_CompanyId_CrmOpportunityId",
                        columns: x => new { x.CompanyId, x.CrmOpportunityId },
                        principalTable: "CrmOpportunities",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_UmiMomOpportunityAssessments_UmiMomMarketIntelligenceRecords_CompanyId_MarketIntelligenceId",
                        columns: x => new { x.CompanyId, x.MarketIntelligenceId },
                        principalTable: "UmiMomMarketIntelligenceRecords",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "UmiMomCashFlowProjections",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    EvaluationId = table.Column<int>(type: "int", nullable: false),
                    PeriodNumber = table.Column<int>(type: "int", nullable: false),
                    ScenarioCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    OpeningCash = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    CertainInflows = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ProbabilisticInflows = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    Outflows = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    ClosingCash = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DiscountRate = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    DiscountedNetCashFlow = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_UmiMomCashFlowProjections", x => x.Id);
                    table.UniqueConstraint("AK_UmiMomCashFlowProjections_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_UmiMomCashFlowProjections_Period", "[PeriodNumber] >= 0");
                    table.ForeignKey(
                        name: "FK_UmiMomCashFlowProjections_UmiMomOrderEvaluations_CompanyId_EvaluationId",
                        columns: x => new { x.CompanyId, x.EvaluationId },
                        principalTable: "UmiMomOrderEvaluations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomCashFlowProjections_CompanyId_EvaluationId_ScenarioCode_PeriodNumber",
                table: "UmiMomCashFlowProjections",
                columns: new[] { "CompanyId", "EvaluationId", "ScenarioCode", "PeriodNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomDecisionApprovals_CompanyId_SubjectType_SubjectId_DecidedAtUtc",
                table: "UmiMomDecisionApprovals",
                columns: new[] { "CompanyId", "SubjectType", "SubjectId", "DecidedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomMarketIntelligenceRecords_CompanyId_ProductCode_MarketSegment_PeriodStart_ModelVersion_ScenarioCode",
                table: "UmiMomMarketIntelligenceRecords",
                columns: new[] { "CompanyId", "ProductCode", "MarketSegment", "PeriodStart", "ModelVersion", "ScenarioCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomOpportunityAssessments_CompanyId_CrmOpportunityId_AssessedAtUtc",
                table: "UmiMomOpportunityAssessments",
                columns: new[] { "CompanyId", "CrmOpportunityId", "AssessedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomOpportunityAssessments_CompanyId_MarketIntelligenceId",
                table: "UmiMomOpportunityAssessments",
                columns: new[] { "CompanyId", "MarketIntelligenceId" });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomOrderEvaluations_CompanyId_CrmOpportunityId",
                table: "UmiMomOrderEvaluations",
                columns: new[] { "CompanyId", "CrmOpportunityId" });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomOrderEvaluations_CompanyId_EvaluationCode",
                table: "UmiMomOrderEvaluations",
                columns: new[] { "CompanyId", "EvaluationCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomOrderEvaluations_CompanyId_SalesOrderId",
                table: "UmiMomOrderEvaluations",
                columns: new[] { "CompanyId", "SalesOrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_UmiMomOrderEvaluations_CompanyId_Status_CreatedAtUtc",
                table: "UmiMomOrderEvaluations",
                columns: new[] { "CompanyId", "Status", "CreatedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "UmiMomCashFlowProjections");

            migrationBuilder.DropTable(
                name: "UmiMomDecisionApprovals");

            migrationBuilder.DropTable(
                name: "UmiMomOpportunityAssessments");

            migrationBuilder.DropTable(
                name: "UmiMomOrderEvaluations");

            migrationBuilder.DropTable(
                name: "UmiMomMarketIntelligenceRecords");
        }
    }
}
