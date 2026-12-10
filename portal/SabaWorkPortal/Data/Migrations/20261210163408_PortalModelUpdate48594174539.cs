using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class PortalModelUpdate48594174539 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionAtUtc",
                table: "EmployeeSuggestions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "DecisionDueAtUtc",
                table: "EmployeeSuggestions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "FirstReviewedAtUtc",
                table: "EmployeeSuggestions",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ReviewDueAtUtc",
                table: "EmployeeSuggestions",
                type: "datetime2",
                nullable: true);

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

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_DecisionDueAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Status", "DecisionDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_ReviewDueAtUtc",
                table: "EmployeeSuggestions",
                columns: new[] { "CompanyId", "Status", "ReviewDueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CompanySuggestionPolicies_CompanyId",
                table: "CompanySuggestionPolicies",
                column: "CompanyId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CompanySuggestionPolicies");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_DecisionDueAtUtc",
                table: "EmployeeSuggestions");

            migrationBuilder.DropIndex(
                name: "IX_EmployeeSuggestions_CompanyId_Status_ReviewDueAtUtc",
                table: "EmployeeSuggestions");

            migrationBuilder.DropColumn(
                name: "DecisionAtUtc",
                table: "EmployeeSuggestions");

            migrationBuilder.DropColumn(
                name: "DecisionDueAtUtc",
                table: "EmployeeSuggestions");

            migrationBuilder.DropColumn(
                name: "FirstReviewedAtUtc",
                table: "EmployeeSuggestions");

            migrationBuilder.DropColumn(
                name: "ReviewDueAtUtc",
                table: "EmployeeSuggestions");
        }
    }
}
