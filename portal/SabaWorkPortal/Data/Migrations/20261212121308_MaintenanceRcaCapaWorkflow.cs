using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceRcaCapaWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaintenanceRootCauseAnalyses",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    WorkOrderId = table.Column<long>(type: "bigint", nullable: false),
                    AnalysisNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Methodology = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    ProblemStatement = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    EvidenceSummary = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    RootCause = table.Column<string>(type: "nvarchar(3000)", maxLength: 3000, nullable: false),
                    ContributingFactors = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    ContainmentAction = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    AnalystUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceRootCauseAnalyses", x => x.Id);
                    table.UniqueConstraint("AK_MaintenanceRootCauseAnalyses_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_MaintenanceRootCauseAnalyses_MaintenanceWorkOrders_CompanyId_WorkOrderId",
                        columns: x => new { x.CompanyId, x.WorkOrderId },
                        principalTable: "MaintenanceWorkOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "MaintenanceCapaActions",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    WorkOrderId = table.Column<long>(type: "bigint", nullable: false),
                    RcaId = table.Column<long>(type: "bigint", nullable: false),
                    ActionNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ActionType = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    ActionDescription = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CompletionEvidence = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EffectivenessCriteria = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EffectivenessEvidence = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    EffectivenessReviewedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EffectivenessReviewedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceCapaActions", x => x.Id);
                    table.UniqueConstraint("AK_MaintenanceCapaActions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_MaintenanceCapaActions_MaintenanceRootCauseAnalyses_CompanyId_RcaId",
                        columns: x => new { x.CompanyId, x.RcaId },
                        principalTable: "MaintenanceRootCauseAnalyses",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_MaintenanceCapaActions_MaintenanceWorkOrders_CompanyId_WorkOrderId",
                        columns: x => new { x.CompanyId, x.WorkOrderId },
                        principalTable: "MaintenanceWorkOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceCapaActions_CompanyId_ActionNumber",
                table: "MaintenanceCapaActions",
                columns: new[] { "CompanyId", "ActionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceCapaActions_CompanyId_RcaId",
                table: "MaintenanceCapaActions",
                columns: new[] { "CompanyId", "RcaId" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceCapaActions_CompanyId_Status_DueAtUtc",
                table: "MaintenanceCapaActions",
                columns: new[] { "CompanyId", "Status", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceCapaActions_CompanyId_WorkOrderId",
                table: "MaintenanceCapaActions",
                columns: new[] { "CompanyId", "WorkOrderId" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRootCauseAnalyses_CompanyId_AnalysisNumber",
                table: "MaintenanceRootCauseAnalyses",
                columns: new[] { "CompanyId", "AnalysisNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceRootCauseAnalyses_CompanyId_WorkOrderId",
                table: "MaintenanceRootCauseAnalyses",
                columns: new[] { "CompanyId", "WorkOrderId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenanceCapaActions");

            migrationBuilder.DropTable(
                name: "MaintenanceRootCauseAnalyses");
        }
    }
}
