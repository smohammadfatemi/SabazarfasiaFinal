using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class MaintenanceReturnToServiceGate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "MaintenanceReturnToServices",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    WorkOrderId = table.Column<long>(type: "bigint", nullable: false),
                    ReleaseNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    InspectionResult = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    SafetyVerification = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    FunctionalTestResult = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    ProductionAcceptance = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    RestrictionsOrConditions = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    RequestedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SubmittedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MaintenanceReturnToServices", x => x.Id);
                    table.UniqueConstraint("AK_MaintenanceReturnToServices_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_MaintenanceReturnToServices_MaintenanceWorkOrders_CompanyId_WorkOrderId",
                        columns: x => new { x.CompanyId, x.WorkOrderId },
                        principalTable: "MaintenanceWorkOrders",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceReturnToServices_CompanyId_ReleaseNumber",
                table: "MaintenanceReturnToServices",
                columns: new[] { "CompanyId", "ReleaseNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceReturnToServices_CompanyId_Status_CreatedAtUtc",
                table: "MaintenanceReturnToServices",
                columns: new[] { "CompanyId", "Status", "CreatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_MaintenanceReturnToServices_CompanyId_WorkOrderId",
                table: "MaintenanceReturnToServices",
                columns: new[] { "CompanyId", "WorkOrderId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MaintenanceReturnToServices");
        }
    }
}
