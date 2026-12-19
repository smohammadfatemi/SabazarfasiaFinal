using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace UmiMom.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddStandaloneScheduleRunAudit : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ScheduleRuns",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RequestJson = table.Column<string>(type: "TEXT", nullable: false),
                    ResultJson = table.Column<string>(type: "TEXT", nullable: false),
                    InputSnapshotHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    OptimizerVersion = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    SolverVersion = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 40, nullable: false),
                    Objective = table.Column<string>(type: "TEXT", maxLength: 80, nullable: false),
                    Makespan = table.Column<int>(type: "INTEGER", nullable: false),
                    ValidationPassed = table.Column<bool>(type: "INTEGER", nullable: false),
                    RequiresHumanApproval = table.Column<bool>(type: "INTEGER", nullable: false),
                    DispatchIssued = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ScheduleRuns", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ScheduleRuns_CreatedAtUtc",
                table: "ScheduleRuns",
                column: "CreatedAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ScheduleRuns");
        }
    }
}
