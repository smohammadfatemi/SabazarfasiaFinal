using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddEmployeeSuggestionWorkflowSelective : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CompanySuggestionPolicies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    MinimumCommitteeVotes = table.Column<int>(type: "int", nullable: false),
                    ReviewSlaDays = table.Column<int>(type: "int", nullable: false),
                    DecisionSlaDays = table.Column<int>(type: "int", nullable: false),
                    RequirePilotForUrgent = table.Column<bool>(type: "bit", nullable: false),
                    RewardPolicyDescription = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CompanySuggestionPolicies", x => x.Id);
                    table.CheckConstraint("CK_CompanySuggestionPolicies_DecisionSla", "[DecisionSlaDays] BETWEEN 1 AND 90");
                    table.CheckConstraint("CK_CompanySuggestionPolicies_MinimumVotes", "[MinimumCommitteeVotes] BETWEEN 1 AND 5");
                    table.CheckConstraint("CK_CompanySuggestionPolicies_ReviewSla", "[ReviewSlaDays] BETWEEN 1 AND 90");
                });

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
                    ReviewDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    FirstReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionDueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DecisionAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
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
                name: "SuggestionAttachments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SuggestionId = table.Column<int>(type: "int", nullable: false),
                    StorageKey = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Length = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuggestionAttachments", x => x.Id);
                    table.CheckConstraint("CK_SuggestionAttachments_Length", "[Length] BETWEEN 1 AND 5242880");
                    table.ForeignKey(
                        name: "FK_SuggestionAttachments_EmployeeSuggestions_CompanyId_SuggestionId",
                        columns: x => new { x.CompanyId, x.SuggestionId },
                        principalTable: "EmployeeSuggestions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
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
                name: "SuggestionEffectivenessReviews",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SuggestionId = table.Column<int>(type: "int", nullable: false),
                    ReviewPeriodMonths = table.Column<int>(type: "int", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    VerifiedNetBenefit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    OutcomeSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EvidenceReference = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ReviewerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IsEffective = table.Column<bool>(type: "bit", nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SuggestionEffectivenessReviews", x => x.Id);
                    table.CheckConstraint("CK_SuggestionEffectivenessReviews_Benefit", "[VerifiedNetBenefit] IS NULL OR [VerifiedNetBenefit] >= (0)");
                    table.CheckConstraint("CK_SuggestionEffectivenessReviews_Period", "[ReviewPeriodMonths] IN (3, 6, 12)");
                    table.ForeignKey(
                        name: "FK_SuggestionEffectivenessReviews_EmployeeSuggestions_CompanyId_SuggestionId",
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
                name: "IX_CompanySuggestionPolicies_CompanyId",
                table: "CompanySuggestionPolicies",
                column: "CompanyId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Category_SubmittedAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Category", "SubmittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_DecisionDueAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Status", "DecisionDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_ReviewDueAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Status", "ReviewDueAtUtc" });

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
                name: "IX_SuggestionAttachments_CompanyId_StorageKey",
                table: "SuggestionAttachments",
                columns: new[] { "CompanyId", "StorageKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionAttachments_CompanyId_SuggestionId_UploadedAtUtc",
                table: "SuggestionAttachments",
                columns: new[] { "CompanyId", "SuggestionId", "UploadedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionContributors_CompanyId_SuggestionId_UserId",
                table: "SuggestionContributors",
                columns: new[] { "CompanyId", "SuggestionId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionEffectivenessReviews_CompanyId_Status_DueAtUtc",
                table: "SuggestionEffectivenessReviews",
                columns: new[] { "CompanyId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionEffectivenessReviews_CompanyId_SuggestionId_ReviewPeriodMonths",
                table: "SuggestionEffectivenessReviews",
                columns: new[] { "CompanyId", "SuggestionId", "ReviewPeriodMonths" },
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanySuggestionPolicies");

            migrationBuilder.DropTable(
                name: "SuggestionAttachments");

            migrationBuilder.DropTable(
                name: "SuggestionContributors");

            migrationBuilder.DropTable(
                name: "SuggestionEffectivenessReviews");

            migrationBuilder.DropTable(
                name: "SuggestionEvents");

            migrationBuilder.DropTable(
                name: "SuggestionReviewVotes");

            migrationBuilder.DropTable(
                name: "EmployeeSuggestions");
        }
    }
}
