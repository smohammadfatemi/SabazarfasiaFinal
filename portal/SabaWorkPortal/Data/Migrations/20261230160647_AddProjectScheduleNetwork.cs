using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    public partial class AddProjectScheduleNetwork : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                            name: "ProjectScheduleActivities",
                            columns: table => new
                            {
                                Id = table.Column<int>(type: "int", nullable: false)
                                    .Annotation("SqlServer:Identity", "1, 1"),
                                CompanyId = table.Column<int>(type: "int", nullable: false),
                                ProjectId = table.Column<int>(type: "int", nullable: false),
                                ActivityCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                                Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                                SequenceOrder = table.Column<int>(type: "int", nullable: false),
                                DurationHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                                RequestedStartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                RequestedFinishAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                ActualStartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                ActualFinishAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                ProgressPercent = table.Column<int>(type: "int", nullable: false),
                                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                                IsMilestone = table.Column<bool>(type: "bit", nullable: false),
                                EarlyStartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                EarlyFinishAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                LateStartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                LateFinishAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                                EarlyStartHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                                EarlyFinishHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                                LateStartHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                                LateFinishHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                                TotalFloatHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                                FreeFloatHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                                IsCritical = table.Column<bool>(type: "bit", nullable: false),
                                LastCalculatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                                UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                            },
                            constraints: table =>
                            {
                                table.PrimaryKey("PK_ProjectScheduleActivities", x => x.Id);
                                table.UniqueConstraint("AK_ProjectScheduleActivities_CompanyId_ProjectId_Id", x => new { x.CompanyId, x.ProjectId, x.Id });
                                table.CheckConstraint("CK_ProjectScheduleActivities_ActualDates_Order", "[ActualStartAt] IS NULL OR [ActualFinishAt] IS NULL OR [ActualFinishAt] >= [ActualStartAt]");
                                table.CheckConstraint("CK_ProjectScheduleActivities_Duration_NonNegative", "[DurationHours] >= (0)");
                                table.CheckConstraint("CK_ProjectScheduleActivities_Milestone_ZeroDuration", "[IsMilestone] = 0 OR [DurationHours] = (0)");
                                table.CheckConstraint("CK_ProjectScheduleActivities_Progress_Range", "[ProgressPercent] >= (0) AND [ProgressPercent] <= (100)");
                                table.CheckConstraint("CK_ProjectScheduleActivities_RequestedDates_Order", "[RequestedStartAt] IS NULL OR [RequestedFinishAt] IS NULL OR [RequestedFinishAt] >= [RequestedStartAt]");
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleActivities_Projects_CompanyId_ProjectId",
                                    columns: x => new { x.CompanyId, x.ProjectId },
                                    principalTable: "Projects",
                                    principalColumns: new[] { "CompanyId", "Id" },
                                    onDelete: ReferentialAction.Cascade);
                            });

            migrationBuilder.CreateTable(
                            name: "ProjectScheduleCalendars",
                            columns: table => new
                            {
                                Id = table.Column<int>(type: "int", nullable: false)
                                    .Annotation("SqlServer:Identity", "1, 1"),
                                CompanyId = table.Column<int>(type: "int", nullable: false),
                                ProjectId = table.Column<int>(type: "int", nullable: false),
                                TimeZoneId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                                WorkingDaysMask = table.Column<int>(type: "int", nullable: false),
                                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                                UpdatedByUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                            },
                            constraints: table =>
                            {
                                table.PrimaryKey("PK_ProjectScheduleCalendars", x => x.Id);
                                table.UniqueConstraint("AK_ProjectScheduleCalendars_CompanyId_ProjectId_Id", x => new { x.CompanyId, x.ProjectId, x.Id });
                                table.CheckConstraint("CK_ProjectScheduleCalendars_WorkingDaysMask", "[WorkingDaysMask] >= (1) AND [WorkingDaysMask] <= (127)");
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleCalendars_Projects_CompanyId_ProjectId",
                                    columns: x => new { x.CompanyId, x.ProjectId },
                                    principalTable: "Projects",
                                    principalColumns: new[] { "CompanyId", "Id" },
                                    onDelete: ReferentialAction.Cascade);
                            });

            migrationBuilder.CreateTable(
                            name: "ProjectScheduleDependencies",
                            columns: table => new
                            {
                                Id = table.Column<int>(type: "int", nullable: false)
                                    .Annotation("SqlServer:Identity", "1, 1"),
                                CompanyId = table.Column<int>(type: "int", nullable: false),
                                ProjectId = table.Column<int>(type: "int", nullable: false),
                                PredecessorActivityId = table.Column<int>(type: "int", nullable: false),
                                SuccessorActivityId = table.Column<int>(type: "int", nullable: false),
                                Type = table.Column<int>(type: "int", nullable: false),
                                LagHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                            },
                            constraints: table =>
                            {
                                table.PrimaryKey("PK_ProjectScheduleDependencies", x => x.Id);
                                table.CheckConstraint("CK_ProjectScheduleDependencies_NoSelfLink", "[PredecessorActivityId] <> [SuccessorActivityId]");
                                table.CheckConstraint("CK_ProjectScheduleDependencies_Type_Range", "[Type] >= 0 AND [Type] <= 3");
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleDependencies_ProjectScheduleActivities_CompanyId_ProjectId_PredecessorActivityId",
                                    columns: x => new { x.CompanyId, x.ProjectId, x.PredecessorActivityId },
                                    principalTable: "ProjectScheduleActivities",
                                    principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                                    onDelete: ReferentialAction.Restrict);
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleDependencies_ProjectScheduleActivities_CompanyId_ProjectId_SuccessorActivityId",
                                    columns: x => new { x.CompanyId, x.ProjectId, x.SuccessorActivityId },
                                    principalTable: "ProjectScheduleActivities",
                                    principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                                    onDelete: ReferentialAction.Restrict);
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleDependencies_Projects_CompanyId_ProjectId",
                                    columns: x => new { x.CompanyId, x.ProjectId },
                                    principalTable: "Projects",
                                    principalColumns: new[] { "CompanyId", "Id" },
                                    onDelete: ReferentialAction.Cascade);
                            });

            migrationBuilder.CreateTable(
                            name: "ProjectScheduleCalendarHolidays",
                            columns: table => new
                            {
                                Id = table.Column<int>(type: "int", nullable: false)
                                    .Annotation("SqlServer:Identity", "1, 1"),
                                CompanyId = table.Column<int>(type: "int", nullable: false),
                                ProjectId = table.Column<int>(type: "int", nullable: false),
                                CalendarId = table.Column<int>(type: "int", nullable: false),
                                Date = table.Column<DateOnly>(type: "date", nullable: false),
                                Title = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false)
                            },
                            constraints: table =>
                            {
                                table.PrimaryKey("PK_ProjectScheduleCalendarHolidays", x => x.Id);
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleCalendarHolidays_ProjectScheduleCalendars_CompanyId_ProjectId_CalendarId",
                                    columns: x => new { x.CompanyId, x.ProjectId, x.CalendarId },
                                    principalTable: "ProjectScheduleCalendars",
                                    principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                                    onDelete: ReferentialAction.Cascade);
                            });

            migrationBuilder.CreateTable(
                            name: "ProjectScheduleCalendarShifts",
                            columns: table => new
                            {
                                Id = table.Column<int>(type: "int", nullable: false)
                                    .Annotation("SqlServer:Identity", "1, 1"),
                                CompanyId = table.Column<int>(type: "int", nullable: false),
                                ProjectId = table.Column<int>(type: "int", nullable: false),
                                CalendarId = table.Column<int>(type: "int", nullable: false),
                                Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                                StartTime = table.Column<TimeOnly>(type: "time", nullable: false),
                                EndTime = table.Column<TimeOnly>(type: "time", nullable: false),
                                SequenceOrder = table.Column<int>(type: "int", nullable: false)
                            },
                            constraints: table =>
                            {
                                table.PrimaryKey("PK_ProjectScheduleCalendarShifts", x => x.Id);
                                table.CheckConstraint("CK_ProjectScheduleCalendarShifts_DifferentTimes", "[StartTime] <> [EndTime]");
                                table.ForeignKey(
                                    name: "FK_ProjectScheduleCalendarShifts_ProjectScheduleCalendars_CompanyId_ProjectId_CalendarId",
                                    columns: x => new { x.CompanyId, x.ProjectId, x.CalendarId },
                                    principalTable: "ProjectScheduleCalendars",
                                    principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                                    onDelete: ReferentialAction.Cascade);
                            });

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleActivities_CompanyId_ProjectId_ActivityCode",
                            table: "ProjectScheduleActivities",
                            columns: new[] { "CompanyId", "ProjectId", "ActivityCode" },
                            unique: true);

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleActivities_CompanyId_ProjectId_SequenceOrder",
                            table: "ProjectScheduleActivities",
                            columns: new[] { "CompanyId", "ProjectId", "SequenceOrder" });

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleCalendarHolidays_CompanyId_ProjectId_CalendarId_Date",
                            table: "ProjectScheduleCalendarHolidays",
                            columns: new[] { "CompanyId", "ProjectId", "CalendarId", "Date" },
                            unique: true);

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleCalendars_CompanyId_ProjectId",
                            table: "ProjectScheduleCalendars",
                            columns: new[] { "CompanyId", "ProjectId" },
                            unique: true);

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_Code",
                            table: "ProjectScheduleCalendarShifts",
                            columns: new[] { "CompanyId", "ProjectId", "CalendarId", "Code" },
                            unique: true);

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleCalendarShifts_CompanyId_ProjectId_CalendarId_SequenceOrder",
                            table: "ProjectScheduleCalendarShifts",
                            columns: new[] { "CompanyId", "ProjectId", "CalendarId", "SequenceOrder" });

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleDependencies_CompanyId_ProjectId_PredecessorActivityId_SuccessorActivityId",
                            table: "ProjectScheduleDependencies",
                            columns: new[] { "CompanyId", "ProjectId", "PredecessorActivityId", "SuccessorActivityId" },
                            unique: true);

            migrationBuilder.CreateIndex(
                            name: "IX_ProjectScheduleDependencies_CompanyId_ProjectId_SuccessorActivityId",
                            table: "ProjectScheduleDependencies",
                            columns: new[] { "CompanyId", "ProjectId", "SuccessorActivityId" });

        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                            name: "ProjectScheduleCalendarHolidays");

            migrationBuilder.DropTable(
                            name: "ProjectScheduleCalendarShifts");

            migrationBuilder.DropTable(
                            name: "ProjectScheduleDependencies");

            migrationBuilder.DropTable(
                            name: "ProjectScheduleCalendars");

            migrationBuilder.DropTable(
                            name: "ProjectScheduleActivities");

        }
    }
}
