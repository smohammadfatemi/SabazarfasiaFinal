using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class UmiMomCrmOpportunityStageEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrmOpportunityStageEvents",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    OpportunityId = table.Column<int>(type: "int", nullable: false),
                    FromStage = table.Column<int>(type: "int", nullable: true),
                    ToStage = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    LossReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    AmountSnapshot = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    CurrencyCodeSnapshot = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: true),
                    ProbabilityPercentSnapshot = table.Column<int>(type: "int", nullable: false),
                    ExpectedCloseAtUtcSnapshot = table.Column<DateTime>(type: "datetime2", nullable: true),
                    SourceSnapshot = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmOpportunityStageEvents", x => x.Id);
                    table.UniqueConstraint("AK_CrmOpportunityStageEvents_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_CrmOpportunityStageEvents_CrmOpportunities_CompanyId_OpportunityId",
                        columns: x => new { x.CompanyId, x.OpportunityId },
                        principalTable: "CrmOpportunities",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrmOpportunityStageEvents_CompanyId_OpportunityId_OccurredAtUtc",
                table: "CrmOpportunityStageEvents",
                columns: new[] { "CompanyId", "OpportunityId", "OccurredAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrmOpportunityStageEvents");
        }
    }
}
