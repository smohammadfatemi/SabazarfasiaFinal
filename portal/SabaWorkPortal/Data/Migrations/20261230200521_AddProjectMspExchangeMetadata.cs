using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectMspExchangeMetadata : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                IF EXISTS (
                    SELECT 1
                    FROM sys.indexes
                    WHERE [name] = N'IX_ProjectScheduleCalendars_CompanyId_ProjectId'
                      AND [object_id] = OBJECT_ID(N'dbo.ProjectScheduleCalendars')
                )
                BEGIN
                    DROP INDEX [IX_ProjectScheduleCalendars_CompanyId_ProjectId]
                    ON [dbo].[ProjectScheduleCalendars];
                END
                """);

            migrationBuilder.AddColumn<int>(
                name: "MspUid",
                table: "ProjectScheduleResources",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "BaseCalendarUid",
                table: "ProjectScheduleCalendars",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsBaseCalendar",
                table: "ProjectScheduleCalendars",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "MspUid",
                table: "ProjectScheduleCalendars",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "ProjectScheduleCalendars",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: false,
                defaultValue: "Project calendar");

            migrationBuilder.AddColumn<int>(
                name: "MspUid",
                table: "ProjectScheduleAssignments",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ActualCost",
                table: "ProjectScheduleActivities",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "BaselineCost",
                table: "ProjectScheduleActivities",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BaselineFinishAt",
                table: "ProjectScheduleActivities",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "BaselineStartAt",
                table: "ProjectScheduleActivities",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "Cost",
                table: "ProjectScheduleActivities",
                type: "decimal(18,2)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MspUid",
                table: "ProjectScheduleActivities",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "OptimisticDurationHours",
                table: "ProjectScheduleActivities",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "OutlineLevel",
                table: "ProjectScheduleActivities",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<decimal>(
                name: "PessimisticDurationHours",
                table: "ProjectScheduleActivities",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CalendarSnapshotJson",
                table: "ProjectBaselines",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ScheduleSnapshotJson",
                table: "ProjectBaselines",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleCalendars_CompanyId_ProjectId",
                table: "ProjectScheduleCalendars",
                columns: new[] { "CompanyId", "ProjectId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleCalendars_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleCalendars",
                columns: new[] { "CompanyId", "ProjectId", "MspUid" },
                unique: true,
                filter: "[MspUid] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectScheduleActivities_PERT_Range",
                table: "ProjectScheduleActivities",
                sql: "([OptimisticDurationHours] IS NULL AND [PessimisticDurationHours] IS NULL) OR ([OptimisticDurationHours] IS NOT NULL AND [PessimisticDurationHours] IS NOT NULL AND [OptimisticDurationHours] > (0) AND [OptimisticDurationHours] <= [DurationHours] AND [PessimisticDurationHours] >= [DurationHours])");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleCalendars_CompanyId_ProjectId",
                table: "ProjectScheduleCalendars");

            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleCalendars_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleCalendars");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectScheduleActivities_PERT_Range",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "MspUid",
                table: "ProjectScheduleResources");

            migrationBuilder.DropColumn(
                name: "BaseCalendarUid",
                table: "ProjectScheduleCalendars");

            migrationBuilder.DropColumn(
                name: "IsBaseCalendar",
                table: "ProjectScheduleCalendars");

            migrationBuilder.DropColumn(
                name: "MspUid",
                table: "ProjectScheduleCalendars");

            migrationBuilder.DropColumn(
                name: "Name",
                table: "ProjectScheduleCalendars");

            migrationBuilder.DropColumn(
                name: "MspUid",
                table: "ProjectScheduleAssignments");

            migrationBuilder.DropColumn(
                name: "ActualCost",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "BaselineCost",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "BaselineFinishAt",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "BaselineStartAt",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "Cost",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "MspUid",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "OptimisticDurationHours",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "OutlineLevel",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "PessimisticDurationHours",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropColumn(
                name: "CalendarSnapshotJson",
                table: "ProjectBaselines");

            migrationBuilder.DropColumn(
                name: "ScheduleSnapshotJson",
                table: "ProjectBaselines");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleCalendars_CompanyId_ProjectId",
                table: "ProjectScheduleCalendars",
                columns: new[] { "CompanyId", "ProjectId" },
                unique: true);
        }
    }
}
