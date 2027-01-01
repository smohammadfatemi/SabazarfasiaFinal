using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class WorkflowEngineCore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "WorkflowDefinitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    WorkflowKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Version = table.Column<int>(type: "int", nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowDefinitions", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowDefinitions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "WorkflowStages",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    StageKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    Sequence = table.Column<int>(type: "int", nullable: false),
                    RequiredRole = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    AssignedUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    SlaHours = table.Column<int>(type: "int", nullable: true),
                    IsStart = table.Column<bool>(type: "bit", nullable: false),
                    IsTerminal = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowStages", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowStages_CompanyId_DefinitionId_Id", x => new { x.CompanyId, x.DefinitionId, x.Id });
                    table.UniqueConstraint("AK_WorkflowStages_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_WorkflowStages_WorkflowDefinitions_CompanyId_DefinitionId",
                        columns: x => new { x.CompanyId, x.DefinitionId },
                        principalTable: "WorkflowDefinitions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowInstances",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    DefinitionVersion = table.Column<int>(type: "int", nullable: false),
                    CurrentStageId = table.Column<int>(type: "int", nullable: false),
                    ReferenceType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ReferenceId = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(240)", maxLength: 240, nullable: false),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    StartedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ConcurrencyToken = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowInstances", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowInstances_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_WorkflowInstances_WorkflowDefinitions_CompanyId_DefinitionId",
                        columns: x => new { x.CompanyId, x.DefinitionId },
                        principalTable: "WorkflowDefinitions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowInstances_WorkflowStages_CompanyId_DefinitionId_CurrentStageId",
                        columns: x => new { x.CompanyId, x.DefinitionId, x.CurrentStageId },
                        principalTable: "WorkflowStages",
                        principalColumns: new[] { "CompanyId", "DefinitionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowTransitions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    DefinitionId = table.Column<int>(type: "int", nullable: false),
                    FromStageId = table.Column<int>(type: "int", nullable: false),
                    ToStageId = table.Column<int>(type: "int", nullable: false),
                    ActionKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    RequiredRole = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowTransitions", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowTransitions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_WorkflowTransitions_WorkflowDefinitions_CompanyId_DefinitionId",
                        columns: x => new { x.CompanyId, x.DefinitionId },
                        principalTable: "WorkflowDefinitions",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowTransitions_WorkflowStages_CompanyId_DefinitionId_FromStageId",
                        columns: x => new { x.CompanyId, x.DefinitionId, x.FromStageId },
                        principalTable: "WorkflowStages",
                        principalColumns: new[] { "CompanyId", "DefinitionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_WorkflowTransitions_WorkflowStages_CompanyId_DefinitionId_ToStageId",
                        columns: x => new { x.CompanyId, x.DefinitionId, x.ToStageId },
                        principalTable: "WorkflowStages",
                        principalColumns: new[] { "CompanyId", "DefinitionId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowHistories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InstanceId = table.Column<int>(type: "int", nullable: false),
                    TaskId = table.Column<int>(type: "int", nullable: true),
                    FromStageId = table.Column<int>(type: "int", nullable: true),
                    ToStageId = table.Column<int>(type: "int", nullable: true),
                    ActionKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowHistories", x => x.Id);
                    table.ForeignKey(
                        name: "FK_WorkflowHistories_WorkflowInstances_CompanyId_InstanceId",
                        columns: x => new { x.CompanyId, x.InstanceId },
                        principalTable: "WorkflowInstances",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "WorkflowTasks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    InstanceId = table.Column<int>(type: "int", nullable: false),
                    StageId = table.Column<int>(type: "int", nullable: false),
                    AssignedToUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    AssignedRole = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CompletedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    DecisionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorkflowTasks", x => x.Id);
                    table.UniqueConstraint("AK_WorkflowTasks_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_WorkflowTasks_WorkflowInstances_CompanyId_InstanceId",
                        columns: x => new { x.CompanyId, x.InstanceId },
                        principalTable: "WorkflowInstances",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_WorkflowTasks_WorkflowStages_CompanyId_StageId",
                        columns: x => new { x.CompanyId, x.StageId },
                        principalTable: "WorkflowStages",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDefinitions_CompanyId_IsPublished_IsActive",
                table: "WorkflowDefinitions",
                columns: new[] { "CompanyId", "IsPublished", "IsActive" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowDefinitions_CompanyId_WorkflowKey_Version",
                table: "WorkflowDefinitions",
                columns: new[] { "CompanyId", "WorkflowKey", "Version" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowHistories_CompanyId_InstanceId_OccurredAtUtc",
                table: "WorkflowHistories",
                columns: new[] { "CompanyId", "InstanceId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstances_CompanyId_DefinitionId_CurrentStageId",
                table: "WorkflowInstances",
                columns: new[] { "CompanyId", "DefinitionId", "CurrentStageId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstances_CompanyId_ReferenceType_ReferenceId",
                table: "WorkflowInstances",
                columns: new[] { "CompanyId", "ReferenceType", "ReferenceId" },
                unique: true,
                filter: "[Status] = N'InProgress'");

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowInstances_CompanyId_Status_DueAtUtc",
                table: "WorkflowInstances",
                columns: new[] { "CompanyId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStages_CompanyId_DefinitionId_Sequence",
                table: "WorkflowStages",
                columns: new[] { "CompanyId", "DefinitionId", "Sequence" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowStages_CompanyId_DefinitionId_StageKey",
                table: "WorkflowStages",
                columns: new[] { "CompanyId", "DefinitionId", "StageKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_CompanyId_AssignedToUserId_Status_DueAtUtc",
                table: "WorkflowTasks",
                columns: new[] { "CompanyId", "AssignedToUserId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_CompanyId_InstanceId_StageId_Status",
                table: "WorkflowTasks",
                columns: new[] { "CompanyId", "InstanceId", "StageId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTasks_CompanyId_StageId",
                table: "WorkflowTasks",
                columns: new[] { "CompanyId", "StageId" });

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTransitions_CompanyId_DefinitionId_FromStageId_ActionKey",
                table: "WorkflowTransitions",
                columns: new[] { "CompanyId", "DefinitionId", "FromStageId", "ActionKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorkflowTransitions_CompanyId_DefinitionId_ToStageId",
                table: "WorkflowTransitions",
                columns: new[] { "CompanyId", "DefinitionId", "ToStageId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "WorkflowHistories");

            migrationBuilder.DropTable(
                name: "WorkflowTasks");

            migrationBuilder.DropTable(
                name: "WorkflowTransitions");

            migrationBuilder.DropTable(
                name: "WorkflowInstances");

            migrationBuilder.DropTable(
                name: "WorkflowStages");

            migrationBuilder.DropTable(
                name: "WorkflowDefinitions");
        }
    }
}
