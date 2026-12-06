using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAdministrativeCorrespondence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdministrativeCorrespondences",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RegistryNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    Direction = table.Column<int>(type: "int", nullable: false),
                    Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    Body = table.Column<string>(type: "nvarchar(max)", maxLength: 12000, nullable: false),
                    SenderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    RecipientName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    SenderOrganization = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    RecipientOrganization = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    OriginDepartment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    DestinationDepartment = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    AssignedToUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Priority = table.Column<int>(type: "int", nullable: false),
                    IsConfidential = table.Column<bool>(type: "bit", nullable: false),
                    RegisteredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AnsweredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ParentCorrespondenceId = table.Column<int>(type: "int", nullable: true),
                    ExternalReference = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Tags = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdministrativeCorrespondences", x => x.Id);
                    table.UniqueConstraint("AK_AdministrativeCorrespondences_CompanyId_Id", x => new { x.CompanyId, x.Id });
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeCorrespondences_CompanyId_AssignedToUserId_DueAtUtc",
                table: "AdministrativeCorrespondences",
                columns: new[] { "CompanyId", "AssignedToUserId", "DueAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeCorrespondences_CompanyId_Direction_Status_RegisteredAtUtc",
                table: "AdministrativeCorrespondences",
                columns: new[] { "CompanyId", "Direction", "Status", "RegisteredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_AdministrativeCorrespondences_CompanyId_RegistryNumber",
                table: "AdministrativeCorrespondences",
                columns: new[] { "CompanyId", "RegistryNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdministrativeCorrespondences");
        }
    }
}
