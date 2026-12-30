using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class CrmTadbirSyncFoundation_20261230 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrmExternalMappings",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    SourceEntityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ExternalPartition = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TargetEntityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TargetEntityId = table.Column<long>(type: "bigint", nullable: false),
                    ExternalVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    LastPayloadHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    FirstSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSyncedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmExternalMappings", x => x.Id);
                    table.UniqueConstraint("AK_CrmExternalMappings_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "CrmSyncRuns",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SourceSystem = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Direction = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Trigger = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CorrelationId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TotalItems = table.Column<int>(type: "int", nullable: false),
                    CreatedCount = table.Column<int>(type: "int", nullable: false),
                    UpdatedCount = table.Column<int>(type: "int", nullable: false),
                    SkippedCount = table.Column<int>(type: "int", nullable: false),
                    FailedCount = table.Column<int>(type: "int", nullable: false),
                    ErrorSummary = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmSyncRuns", x => x.Id);
                    table.UniqueConstraint("AK_CrmSyncRuns_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateTable(
                name: "CrmSyncItems",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    SyncRunId = table.Column<long>(type: "bigint", nullable: false),
                    SourceEntityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    ExternalPartition = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    ExternalId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    TargetEntityType = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    TargetEntityId = table.Column<long>(type: "bigint", nullable: true),
                    Operation = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    PayloadHash = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ErrorCode = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                    ErrorMessage = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    AttemptCount = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    FinishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmSyncItems", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmSyncItems_CrmSyncRuns_CompanyId_SyncRunId",
                        columns: x => new { x.CompanyId, x.SyncRunId },
                        principalTable: "CrmSyncRuns",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrmExternalMappings_CompanyId_SourceSystem_SourceEntityType_ExternalPartition_ExternalId",
                table: "CrmExternalMappings",
                columns: new[] { "CompanyId", "SourceSystem", "SourceEntityType", "ExternalPartition", "ExternalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmExternalMappings_CompanyId_TargetEntityType_TargetEntityId",
                table: "CrmExternalMappings",
                columns: new[] { "CompanyId", "TargetEntityType", "TargetEntityId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmSyncItems_CompanyId_Status_StartedAtUtc",
                table: "CrmSyncItems",
                columns: new[] { "CompanyId", "Status", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmSyncItems_CompanyId_SyncRunId_SourceEntityType_ExternalPartition_ExternalId",
                table: "CrmSyncItems",
                columns: new[] { "CompanyId", "SyncRunId", "SourceEntityType", "ExternalPartition", "ExternalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmSyncRuns_CompanyId_SourceSystem_Status_StartedAtUtc",
                table: "CrmSyncRuns",
                columns: new[] { "CompanyId", "SourceSystem", "Status", "StartedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrmExternalMappings");

            migrationBuilder.DropTable(
                name: "CrmSyncItems");

            migrationBuilder.DropTable(
                name: "CrmSyncRuns");
        }
    }
}
