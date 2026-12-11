using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueSuggestionSlaReminderEventIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_SuggestionEvents_CompanyId_SuggestionId_EventType",
                table: "SuggestionEvents",
                columns: new[] { "CompanyId", "SuggestionId", "EventType" },
                unique: true,
                filter: "[EventType] IN ('SlaReviewOverdueNotified', 'SlaDecisionOverdueNotified')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_SuggestionEvents_CompanyId_SuggestionId_EventType",
                table: "SuggestionEvents");
        }
    }
}
