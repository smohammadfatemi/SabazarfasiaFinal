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
                name: "ProductionBoms",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ProductItemId = table.Column<int>(type: "int", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    EffectiveFromUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionBoms", x => x.Id);
                    table.UniqueConstraint("AK_ProductionBoms_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProductionBoms_RevisionPositive", "[Revision] > (0)");
                    table.ForeignKey(
                        name: "FK_ProductionBoms_InventoryItems_CompanyId_ProductItemId",
                        columns: x => new { x.CompanyId, x.ProductItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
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

            migrationBuilder.CreateTable(
                name: "ProductionBomLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    BomId = table.Column<int>(type: "int", nullable: false),
                    MaterialItemId = table.Column<int>(type: "int", nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    QuantityPerUnit = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    ScrapAllowancePercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    OperationName = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionBomLines", x => x.Id);
                    table.CheckConstraint("CK_ProductionBomLines_QuantityPositive", "[QuantityPerUnit] > (0)");
                    table.CheckConstraint("CK_ProductionBomLines_ScrapRange", "[ScrapAllowancePercent] >= (0) AND [ScrapAllowancePercent] <= (100)");
                    table.ForeignKey(
                        name: "FK_ProductionBomLines_InventoryItems_CompanyId_MaterialItemId",
                        columns: x => new { x.CompanyId, x.MaterialItemId },
                        principalTable: "InventoryItems",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProductionBomLines_ProductionBoms_CompanyId_BomId",
                        columns: x => new { x.CompanyId, x.BomId },
                        principalTable: "ProductionBoms",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProductionOrders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    OrderNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    BomId = table.Column<int>(type: "int", nullable: false),
                    PlannedQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    GoodQuantity = table.Column<decimal>(type: "decimal(18,6)", precision: 18, scale: 6, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PlannedStartUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    PlannedEndUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProductionOrders", x => x.Id);
                    table.UniqueConstraint("AK_ProductionOrders_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_ProductionOrders_GoodQuantityNonNegative", "[GoodQuantity] >= (0)");
                    table.CheckConstraint("CK_ProductionOrders_PlannedQuantityPositive", "[PlannedQuantity] > (0)");
                    table.ForeignKey(
                        name: "FK_ProductionOrders_ProductionBoms_CompanyId_BomId",
                        columns: x => new { x.CompanyId, x.BomId },
                        principalTable: "ProductionBoms",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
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
                name: "IX_ProductionBomLines_CompanyId_BomId_Sequence",
                table: "ProductionBomLines",
                columns: new[] { "CompanyId", "BomId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBomLines_CompanyId_MaterialItemId",
                table: "ProductionBomLines",
                columns: new[] { "CompanyId", "MaterialItemId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionBoms_CompanyId_ProductItemId_Code_Revision",
                table: "ProductionBoms",
                columns: new[] { "CompanyId", "ProductItemId", "Code", "Revision" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_BomId_Status",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "BomId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_ProductionOrders_CompanyId_OrderNumber",
                table: "ProductionOrders",
                columns: new[] { "CompanyId", "OrderNumber" },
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
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProductionBomLines");

            migrationBuilder.DropTable(
                name: "ProductionOrders");

            migrationBuilder.DropTable(
                name: "SuggestionContributors");

            migrationBuilder.DropTable(
                name: "SuggestionEvents");

            migrationBuilder.DropTable(
                name: "SuggestionReviewVotes");

            migrationBuilder.DropTable(
                name: "ProductionBoms");

            migrationBuilder.DropTable(
                name: "EmployeeSuggestions");
        }
    }
}
