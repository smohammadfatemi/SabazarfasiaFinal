using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectScheduleWeekdayShifts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_Code",
                table: "ProjectScheduleCalendarShifts");

            migrationBuilder.AddColumn<int>(
                name: "DayOfWeek",
                table: "ProjectScheduleCalendarShifts",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_Code",
                table: "ProjectScheduleCalendarShifts",
                columns: new[] { "CompanyId", "ProjectId", "CalendarId", "Code" },
                unique: true,
                filter: "[DayOfWeek] IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_DayOfWeek_Code",
                table: "ProjectScheduleCalendarShifts",
                columns: new[] { "CompanyId", "ProjectId", "CalendarId", "DayOfWeek", "Code" },
                unique: true,
                filter: "[DayOfWeek] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectScheduleCalendarShifts_DayOfWeek_Range",
                table: "ProjectScheduleCalendarShifts",
                sql: "[DayOfWeek] IS NULL OR ([DayOfWeek] >= (0) AND [DayOfWeek] <= (6))");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_Code",
                table: "ProjectScheduleCalendarShifts");

            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_DayOfWeek_Code",
                table: "ProjectScheduleCalendarShifts");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectScheduleCalendarShifts_DayOfWeek_Range",
                table: "ProjectScheduleCalendarShifts");

            migrationBuilder.DropColumn(
                name: "DayOfWeek",
                table: "ProjectScheduleCalendarShifts");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_Code",
                table: "ProjectScheduleCalendarShifts",
                columns: new[] { "CompanyId", "ProjectId", "CalendarId", "Code" },
                unique: true);
        }
    }
}
