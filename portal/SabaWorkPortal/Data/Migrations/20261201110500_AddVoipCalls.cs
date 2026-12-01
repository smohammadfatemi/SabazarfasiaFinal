using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddVoipCalls : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "VoipCalls",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Provider = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    ExternalCallId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CustomerId = table.Column<int>(type: "int", nullable: true),
                    CallerNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CallerNumberNormalized = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    CalledNumber = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CalledNumberNormalized = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Extension = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    Direction = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                    Disposition = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    AnsweredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    DurationSeconds = table.Column<int>(type: "int", nullable: false),
                    RecordingReference = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ImportedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_VoipCalls", x => x.Id);
                    table.ForeignKey(
                        name: "FK_VoipCalls_CrmCustomers_CompanyId_CustomerId",
                        columns: x => new { x.CompanyId, x.CustomerId },
                        principalTable: "CrmCustomers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_VoipCalls_CompanyId_CustomerId_StartedAtUtc",
                table: "VoipCalls",
                columns: new[] { "CompanyId", "CustomerId", "StartedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_VoipCalls_CompanyId_Provider_ExternalCallId",
                table: "VoipCalls",
                columns: new[] { "CompanyId", "Provider", "ExternalCallId" },
                unique: true);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(name: "VoipCalls");
        }
    }
}
