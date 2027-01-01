using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class OptimizePortalNoteReminderLookup : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Notes_CompanyId_UserId_ReminderAtUtc",
                table: "Notes",
                columns: new[] { "CompanyId", "UserId", "ReminderAtUtc" },
                filter: "[ReminderAtUtc] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Notes_CompanyId_UserId_ReminderAtUtc",
                table: "Notes");
        }
    }
}
