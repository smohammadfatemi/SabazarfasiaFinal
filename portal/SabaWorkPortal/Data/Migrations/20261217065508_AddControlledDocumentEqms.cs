using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261217065508_AddControlledDocumentEqms")]
public sealed class AddControlledDocumentEqms : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ControlledDocuments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                DocumentCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                DocumentType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                Version = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                StoredFileName = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                FileSize = table.Column<long>(type: "bigint", nullable: false),
                UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                UploadedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                ApprovedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                EffectiveAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                SupersededAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                IsCurrent = table.Column<bool>(type: "bit", nullable: false)
            },
            constraints: table => table.PrimaryKey("PK_ControlledDocuments", x => x.Id));

        migrationBuilder.CreateTable(
            name: "DocumentChangeRequests",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ControlledDocumentId = table.Column<int>(type: "int", nullable: false),
                ChangeReason = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                RequestedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                AssignedControllerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                DecisionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                RequestedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                AppliedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table => table.PrimaryKey("PK_DocumentChangeRequests", x => x.Id));

        migrationBuilder.CreateIndex("IX_ControlledDocuments_CompanyId_DocumentCode_Version", "ControlledDocuments", new[] { "CompanyId", "DocumentCode", "Version" }, unique: true);
        migrationBuilder.CreateIndex("IX_ControlledDocuments_CompanyId_IsCurrent_Status", "ControlledDocuments", new[] { "CompanyId", "IsCurrent", "Status" });
        migrationBuilder.CreateIndex("IX_DocumentChangeRequests_CompanyId_AssignedControllerUserId_Status", "DocumentChangeRequests", new[] { "CompanyId", "AssignedControllerUserId", "Status" });
        migrationBuilder.CreateIndex("IX_DocumentChangeRequests_CompanyId_Status_RequestedAtUtc", "DocumentChangeRequests", new[] { "CompanyId", "Status", "RequestedAtUtc" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("DocumentChangeRequests");
        migrationBuilder.DropTable("ControlledDocuments");
    }
}
