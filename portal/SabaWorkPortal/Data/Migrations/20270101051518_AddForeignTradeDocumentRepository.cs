using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddForeignTradeDocumentRepository : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ForeignTradeDocuments",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    RelatedEntityType = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false),
                    RelatedEntityId = table.Column<int>(type: "int", nullable: false),
                    DocumentCategory = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                    FileExtension = table.Column<string>(type: "nvarchar(12)", maxLength: 12, nullable: false),
                    ContentType = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    StoredFileName = table.Column<string>(type: "nvarchar(180)", maxLength: 180, nullable: false),
                    Sha256 = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    FileSize = table.Column<long>(type: "bigint", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    UploadedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    UploadedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ForeignTradeDocuments", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignTradeDocuments_CompanyId_RelatedEntityType_RelatedEntityId_UploadedAtUtc",
                table: "ForeignTradeDocuments",
                columns: new[] { "CompanyId", "RelatedEntityType", "RelatedEntityId", "UploadedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_ForeignTradeDocuments_CompanyId_Sha256",
                table: "ForeignTradeDocuments",
                columns: new[] { "CompanyId", "Sha256" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ForeignTradeDocuments");
        }
    }
}
