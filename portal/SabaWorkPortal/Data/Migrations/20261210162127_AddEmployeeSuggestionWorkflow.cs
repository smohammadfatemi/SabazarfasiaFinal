using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeSuggestionWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EmployeeSuggestions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    TrackingCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProblemStatement = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ProposedSolution = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    ExpectedBenefit = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Department = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    AffectedArea = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Category = table.Column<int>(type: "int", nullable: false),
                    IsUrgent = table.Column<bool>(type: "bit", nullable: false),
                    SubmittedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    TechnicalScore = table.Column<int>(type: "int", nullable: true),
                    EconomicScore = table.Column<int>(type: "int", nullable: true),
                    SafetyQualityScore = table.Column<int>(type: "int", nullable: true),
                    ReviewNotes = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: true),
                    DecisionReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ImplementationOwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    PilotStartUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PilotEndUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PilotBaseline = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    PilotTarget = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    VerifiedGrossBenefit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ImplementationCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    VerifiedNetBenefit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    BenefitEvidenceReference = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    BenefitVerifiedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    FinanceVerificationNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    BenefitVerifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProposedRewardAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    ApprovedRewardAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    RewardApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    RewardPaidByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    RolloutReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    SopReference = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    TrainingEvidenceReference = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    EffectivenessReviewDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RewardPaymentReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    RewardPaidAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RewardApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastUpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeSuggestions", x => x.Id);
                    table.UniqueConstraint("AK_EmployeeSuggestions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_EmployeeSuggestions_BenefitsNonNegative", "([VerifiedGrossBenefit] IS NULL OR [VerifiedGrossBenefit] >= (0)) AND ([ImplementationCost] IS NULL OR [ImplementationCost] >= (0))");
                    table.CheckConstraint("CK_EmployeeSuggestions_EconomicScoreRange", "[EconomicScore] IS NULL OR ([EconomicScore] BETWEEN 0 AND 100)");
                    table.CheckConstraint("CK_EmployeeSuggestions_RewardsNonNegative", "([ProposedRewardAmount] IS NULL OR [ProposedRewardAmount] >= (0)) AND ([ApprovedRewardAmount] IS NULL OR [ApprovedRewardAmount] >= (0))");
                    table.CheckConstraint("CK_EmployeeSuggestions_SafetyQualityScoreRange", "[SafetyQualityScore] IS NULL OR ([SafetyQualityScore] BETWEEN 0 AND 100)");
                    table.CheckConstraint("CK_EmployeeSuggestions_TechnicalScoreRange", "[TechnicalScore] IS NULL OR ([TechnicalScore] BETWEEN 0 AND 100)");
                });

            migrationBuilder.CreateTable(
                name: "SuggestionContributors",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SuggestionId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    IsPrimarySubmitter = table.Column<bool>(type: "bit", nullable: false),
                    AddedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuggestionContributors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SuggestionContributors_EmployeeSuggestions_CompanyId_SuggestionId",
                        columns: x => new { x.CompanyId, x.SuggestionId },
                        principalTable: "EmployeeSuggestions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SuggestionEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SuggestionId = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    EventType = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Details = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuggestionEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_SuggestionEvents_EmployeeSuggestions_CompanyId_SuggestionId",
                        columns: x => new { x.CompanyId, x.SuggestionId },
                        principalTable: "EmployeeSuggestions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "SuggestionReviewVotes",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SuggestionId = table.Column<int>(type: "int", nullable: false),
                    ReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    TechnicalScore = table.Column<int>(type: "int", nullable: false),
                    EconomicScore = table.Column<int>(type: "int", nullable: false),
                    SafetyQualityScore = table.Column<int>(type: "int", nullable: false),
                    Recommendation = table.Column<int>(type: "int", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                    VotedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuggestionReviewVotes", x => x.Id);
                    table.CheckConstraint("CK_SuggestionReviewVotes_ScoresRange", "[TechnicalScore] BETWEEN 0 AND 100 AND [EconomicScore] BETWEEN 0 AND 100 AND [SafetyQualityScore] BETWEEN 0 AND 100");
                    table.ForeignKey(
                        name: "FK_SuggestionReviewVotes_EmployeeSuggestions_CompanyId_SuggestionId",
                        columns: x => new { x.CompanyId, x.SuggestionId },
                        principalTable: "EmployeeSuggestions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Category_SubmittedAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Category", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_SubmittedAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Status", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_TrackingCode",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "TrackingCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionContributors_CompanyId_SuggestionId_UserId",
                table: "SuggestionContributors",
                columns: new[] { "CompanyId", "SuggestionId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionEvents_CompanyId_SuggestionId_OccurredAtUtc",
                table: "SuggestionEvents",
                columns: new[] { "CompanyId", "SuggestionId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionReviewVotes_CompanyId_SuggestionId_ReviewerUserId",
                table: "SuggestionReviewVotes",
                columns: new[] { "CompanyId", "SuggestionId", "ReviewerUserId" },
                unique: true);
            migrationBuilder.AddCheckConstraint(
                name: "CK_ProductionBoms_RevisionPositive",
                table: "ProductionBoms",
                sql: "[Revision] > (0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(name: "CK_ProductionBoms_RevisionPositive", table: "ProductionBoms");

            migrationBuilder.DropTable(
                name: "SuggestionContributors");

            migrationBuilder.DropTable(
                name: "SuggestionEvents");

            migrationBuilder.DropTable(
                name: "SuggestionReviewVotes");

            migrationBuilder.DropTable(
                name: "EmployeeSuggestions");
        }
    }
}
