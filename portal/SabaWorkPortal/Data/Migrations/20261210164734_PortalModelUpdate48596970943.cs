using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class PortalModelUpdate48596970943 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionEffectivenessReviews_CompanyId_Status_DueAtUtc",
                table: "SuggestionEffectivenessReviews",
                columns: new[] { "CompanyId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_SuggestionEffectivenessReviews_CompanyId_SuggestionId_ReviewPeriodMonths",
                table: "SuggestionEffectivenessReviews",
                columns: new[] { "CompanyId", "SuggestionId", "ReviewPeriodMonths" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "SuggestionEffectivenessReviews");
        }
    }
}
