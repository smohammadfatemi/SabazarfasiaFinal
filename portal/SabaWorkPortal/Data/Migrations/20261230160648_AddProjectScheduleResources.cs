using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectScheduleResources : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "UpdatedByUserId",
                table: "ProjectScheduleCalendars",
                type: "nvarchar(450)",
                maxLength: 450,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldNullable: true);

            migrationBuilder.CreateTable(
                name: "ProjectScheduleResources",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    ResourceCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    ResourceType = table.Column<int>(type: "int", nullable: false),
                    MaxUnits = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    StandardRatePerHour = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    OvertimeRatePerHour = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CostPerUse = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CalendarId = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectScheduleResources", x => x.Id);
                    table.UniqueConstraint("AK_ProjectScheduleResources_CompanyId_ProjectId_Id", x => new { x.CompanyId, x.ProjectId, x.Id });
                    table.CheckConstraint("CK_ProjectScheduleResources_MaxUnits_Range", "[MaxUnits] > (0) AND [MaxUnits] <= (10)");
                    table.CheckConstraint("CK_ProjectScheduleResources_Rates_NonNegative", "[StandardRatePerHour] >= (0) AND [OvertimeRatePerHour] >= (0) AND [CostPerUse] >= (0)");
                    table.CheckConstraint("CK_ProjectScheduleResources_Type_Range", "[ResourceType] >= 0 AND [ResourceType] <= 2");
                    table.ForeignKey(
                        name: "FK_ProjectScheduleResources_ProjectScheduleCalendars_CompanyId_ProjectId_CalendarId",
                        columns: x => new { x.CompanyId, x.ProjectId, x.CalendarId },
                        principalTable: "ProjectScheduleCalendars",
                        principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectScheduleResources_Projects_CompanyId_ProjectId",
                        columns: x => new { x.CompanyId, x.ProjectId },
                        principalTable: "Projects",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ProjectScheduleAssignments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    ActivityId = table.Column<int>(type: "int", nullable: false),
                    ResourceId = table.Column<int>(type: "int", nullable: false),
                    Units = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    WorkHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ActualWorkHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RemainingWorkHours = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    PlannedCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ActualCost = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    ActualStartAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ActualFinishAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ProjectScheduleAssignments", x => x.Id);
                    table.UniqueConstraint("AK_ProjectScheduleAssignments_CompanyId_ProjectId_Id", x => new { x.CompanyId, x.ProjectId, x.Id });
                    table.CheckConstraint("CK_ProjectScheduleAssignments_ActualDates_Order", "[ActualStartAt] IS NULL OR [ActualFinishAt] IS NULL OR [ActualFinishAt] >= [ActualStartAt]");
                    table.CheckConstraint("CK_ProjectScheduleAssignments_Cost_NonNegative", "[PlannedCost] >= (0) AND [ActualCost] >= (0)");
                    table.CheckConstraint("CK_ProjectScheduleAssignments_Units_Range", "[Units] > (0) AND [Units] <= (10)");
                    table.CheckConstraint("CK_ProjectScheduleAssignments_Work_NonNegative", "[WorkHours] >= (0) AND [ActualWorkHours] >= (0) AND [RemainingWorkHours] >= (0)");
                    table.ForeignKey(
                        name: "FK_ProjectScheduleAssignments_ProjectScheduleActivities_CompanyId_ProjectId_ActivityId",
                        columns: x => new { x.CompanyId, x.ProjectId, x.ActivityId },
                        principalTable: "ProjectScheduleActivities",
                        principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectScheduleAssignments_ProjectScheduleResources_CompanyId_ProjectId_ResourceId",
                        columns: x => new { x.CompanyId, x.ProjectId, x.ResourceId },
                        principalTable: "ProjectScheduleResources",
                        principalColumns: new[] { "CompanyId", "ProjectId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_ProjectScheduleAssignments_Projects_CompanyId_ProjectId",
                        columns: x => new { x.CompanyId, x.ProjectId },
                        principalTable: "Projects",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleAssignments_CompanyId_ProjectId_ActivityId_ResourceId",
                table: "ProjectScheduleAssignments",
                columns: new[] { "CompanyId", "ProjectId", "ActivityId", "ResourceId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleAssignments_CompanyId_ProjectId_ResourceId_ActivityId",
                table: "ProjectScheduleAssignments",
                columns: new[] { "CompanyId", "ProjectId", "ResourceId", "ActivityId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleResources_CompanyId_ProjectId_CalendarId",
                table: "ProjectScheduleResources",
                columns: new[] { "CompanyId", "ProjectId", "CalendarId" });

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleResources_CompanyId_ProjectId_ResourceCode",
                table: "ProjectScheduleResources",
                columns: new[] { "CompanyId", "ProjectId", "ResourceCode" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ProjectScheduleResources_CompanyId_ProjectId_ResourceType_IsActive",
                table: "ProjectScheduleResources",
                columns: new[] { "CompanyId", "ProjectId", "ResourceType", "IsActive" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ProjectScheduleAssignments");

            migrationBuilder.DropTable(
                name: "ProjectScheduleResources");

            migrationBuilder.AlterColumn<string>(
                name: "UpdatedByUserId",
                table: "ProjectScheduleCalendars",
                type: "nvarchar(max)",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "nvarchar(450)",
                oldMaxLength: 450,
                oldNullable: true);
        }
    }
}
