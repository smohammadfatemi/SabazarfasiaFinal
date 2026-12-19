using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261208150000_AddFormalCorrespondence")]
public sealed class AddFormalCorrespondence : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "CorrespondenceRegistries",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CurrentYear = table.Column<int>(type: "int", nullable: false),
                LastIncomingNumber = table.Column<int>(type: "int", nullable: false),
                LastOutgoingNumber = table.Column<int>(type: "int", nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CorrespondenceRegistries", x => x.Id);
                table.UniqueConstraint("AK_CorrespondenceRegistries_CompanyId_Id", x => new { x.CompanyId, x.Id });
            });

        migrationBuilder.CreateIndex(name: "IX_CorrespondenceRegistries_CompanyId_Code",
            table: "CorrespondenceRegistries", columns: new[] { "CompanyId", "Code" }, unique: true);

        migrationBuilder.CreateTable(
            name: "CorrespondenceLetters",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                RegistryId = table.Column<int>(type: "int", nullable: false),
                Direction = table.Column<string>(type: "nvarchar(16)", maxLength: 16, nullable: false),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                RegisterYear = table.Column<int>(type: "int", nullable: true),
                RegisterNumber = table.Column<int>(type: "int", nullable: true),
                RegisterCode = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                SenderName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                SenderOrganization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                SenderReferenceNumber = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                SenderLetterDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                RecipientName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                RecipientOrganization = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                SignerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                Classification = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                Keywords = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Summary = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: true),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                RegisteredByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RegisteredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                AnnulmentReason = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CorrespondenceLetters", x => x.Id);
                table.UniqueConstraint("AK_CorrespondenceLetters_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey("FK_CorrespondenceLetters_CorrespondenceRegistries_CompanyId_RegistryId",
                    x => new { x.CompanyId, x.RegistryId }, "CorrespondenceRegistries", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(name: "IX_CorrespondenceLetters_CompanyId_RegistryId_Direction_RegisterYear_RegisterNumber",
            table: "CorrespondenceLetters", columns: new[] { "CompanyId", "RegistryId", "Direction", "RegisterYear", "RegisterNumber" },
            unique: true, filter: "[RegisterNumber] IS NOT NULL");
        migrationBuilder.CreateIndex(name: "IX_CorrespondenceLetters_CompanyId_Direction_Status_CreatedAtUtc",
            table: "CorrespondenceLetters", columns: new[] { "CompanyId", "Direction", "Status", "CreatedAtUtc" });

        migrationBuilder.CreateTable(
            name: "CorrespondenceRoutes",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                LetterId = table.Column<long>(type: "bigint", nullable: false),
                FromUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                ToUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                Note = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                DueAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                RoutedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                SeenAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ActionedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                ActionNote = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CorrespondenceRoutes", x => x.Id);
                table.ForeignKey("FK_CorrespondenceRoutes_CorrespondenceLetters_CompanyId_LetterId",
                    x => new { x.CompanyId, x.LetterId }, "CorrespondenceLetters", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex(name: "IX_CorrespondenceRoutes_CompanyId_ToUserId_ActionedAtUtc_RoutedAtUtc",
            table: "CorrespondenceRoutes", columns: new[] { "CompanyId", "ToUserId", "ActionedAtUtc", "RoutedAtUtc" });

        migrationBuilder.CreateTable(
            name: "CorrespondenceAttachments",
            columns: table => new
            {
                Id = table.Column<long>(type: "bigint", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                LetterId = table.Column<long>(type: "bigint", nullable: false),
                StoredName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                OriginalName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                UploadedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_CorrespondenceAttachments", x => x.Id);
                table.ForeignKey("FK_CorrespondenceAttachments_CorrespondenceLetters_CompanyId_LetterId",
                    x => new { x.CompanyId, x.LetterId }, "CorrespondenceLetters", new[] { "CompanyId", "Id" }, onDelete: ReferentialAction.Cascade);
            });
        migrationBuilder.CreateIndex(name: "IX_CorrespondenceAttachments_CompanyId_LetterId", table: "CorrespondenceAttachments", columns: new[] { "CompanyId", "LetterId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "CorrespondenceAttachments");
        migrationBuilder.DropTable(name: "CorrespondenceRoutes");
        migrationBuilder.DropTable(name: "CorrespondenceLetters");
        migrationBuilder.DropTable(name: "CorrespondenceRegistries");
    }
}
