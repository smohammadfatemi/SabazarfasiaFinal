using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class ConfigureMspExchangeConstraintsAndIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<bool>(
                name: "IsBaseCalendar",
                table: "ProjectScheduleCalendars",
                type: "bit",
                nullable: false,
                defaultValue: true,
                oldClrType: typeof(bool),
                oldType: "bit");

            migrationBuilder.AlterColumn<int>(
                name: "OutlineLevel",
                table: "ProjectScheduleActivities",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleResources_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleResources",
                columns: new[] { "CompanyId", "ProjectId", "MspUid" },
                unique: true,
                filter: "[MspUid] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleAssignments_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleAssignments",
                columns: new[] { "CompanyId", "ProjectId", "MspUid" },
                unique: true,
                filter: "[MspUid] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleActivities_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleActivities",
                columns: new[] { "CompanyId", "ProjectId", "MspUid" },
                unique: true,
                filter: "[MspUid] IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectScheduleActivities_BaselineDates_Order",
                table: "ProjectScheduleActivities",
                sql: "[BaselineStartAt] IS NULL OR [BaselineFinishAt] IS NULL OR [BaselineFinishAt] >= [BaselineStartAt]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectScheduleActivities_Cost_NonNegative",
                table: "ProjectScheduleActivities",
                sql: "([BaselineCost] IS NULL OR [BaselineCost] >= (0)) AND ([Cost] IS NULL OR [Cost] >= (0)) AND ([ActualCost] IS NULL OR [ActualCost] >= (0))");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectScheduleActivities_OutlineLevel_Range",
                table: "ProjectScheduleActivities",
                sql: "[OutlineLevel] >= (1) AND [OutlineLevel] <= (10)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleResources_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleResources");

            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleAssignments_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleAssignments");

            migrationBuilder.DropIndex(
                name: "IX_ProjectScheduleActivities_CompanyId_ProjectId_MspUid",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectScheduleActivities_BaselineDates_Order",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectScheduleActivities_Cost_NonNegative",
                table: "ProjectScheduleActivities");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectScheduleActivities_OutlineLevel_Range",
                table: "ProjectScheduleActivities");

            migrationBuilder.AlterColumn<bool>(
                name: "IsBaseCalendar",
                table: "ProjectScheduleCalendars",
                type: "bit",
                nullable: false,
                oldClrType: typeof(bool),
                oldType: "bit",
                oldDefaultValue: true);

            migrationBuilder.AlterColumn<int>(
                name: "OutlineLevel",
                table: "ProjectScheduleActivities",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);
        }
    }
}
