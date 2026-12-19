using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddKnowledgeBaseArticles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "KnowledgeArticles",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Category = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    IsPublished = table.Column<bool>(type: "bit", nullable: false),
                    IsPinned = table.Column<bool>(type: "bit", nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    UpdatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PublishedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_KnowledgeArticles", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeArticles_CompanyId_IsPinned_UpdatedAtUtc",
                table: "KnowledgeArticles",
                columns: new[] { "CompanyId", "IsPinned", "UpdatedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_KnowledgeArticles_CompanyId_IsPublished_Category",
                table: "KnowledgeArticles",
                columns: new[] { "CompanyId", "IsPublished", "Category" });

            migrationBuilder.Sql("""
                INSERT INTO dbo.KnowledgeArticles
                    (CompanyId, Title, Category, Summary, Content, Tags, IsPublished, IsPinned, CreatedAtUtc, UpdatedAtUtc, PublishedAtUtc)
                SELECT c.Id, v.Title, v.Category, v.Summary, v.Content, v.Tags, 1, v.IsPinned, SYSUTCDATETIME(), SYSUTCDATETIME(), SYSUTCDATETIME()
                FROM dbo.Companies AS c
                CROSS JOIN (VALUES
                    (N'Ø«Ø¨Øª Ùˆ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ Ø¯Ø±Ø®ÙˆØ§Ø³Øªâ€ŒÙ‡Ø§ÛŒ Ø³Ø§Ø²Ù…Ø§Ù†ÛŒ', N'ÙØ±Ø¢ÛŒÙ†Ø¯Ù‡Ø§', N'Ø±ÙˆØ´ Ø«Ø¨Øª Ø¯Ø±Ø®ÙˆØ§Ø³ØªØŒ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ ÙˆØ¶Ø¹ÛŒØª Ùˆ ØªÚ©Ù…ÛŒÙ„ Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ù…ÙˆØ±Ø¯Ù†ÛŒØ§Ø².', N'Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø±Ø§ Ø§Ø² ÙØ±Ù… Ù…Ø±ØªØ¨Ø· Ø«Ø¨Øª Ú©Ù†ÛŒØ¯ØŒ Ø´Ø±Ø­ Ø±ÙˆØ´Ù† Ùˆ Ù…Ø³ØªÙ†Ø¯Ø§Øª Ù„Ø§Ø²Ù… Ø±Ø§ Ø§Ø¶Ø§ÙÙ‡ Ú©Ù†ÛŒØ¯ØŒ Ú©Ø¯ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ Ø±Ø§ Ù†Ú¯Ù‡ Ø¯Ø§Ø±ÛŒØ¯ Ùˆ ÙˆØ¶Ø¹ÛŒØª Ø±Ø§ Ø§Ø² Ø¨Ø®Ø´ Ø¯Ø±Ø®ÙˆØ§Ø³Øªâ€ŒÙ‡Ø§ÛŒ Ù…Ù† Ø¯Ù†Ø¨Ø§Ù„ Ú©Ù†ÛŒØ¯. Ø¨Ø±Ø§ÛŒ Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ Ø§Ø² ÙØ±Ù… Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ Ø§Ø³ØªÙØ§Ø¯Ù‡ Ú©Ù†ÛŒØ¯Ø› Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø¯Ù…Øª ÙÙ†Ø§ÙˆØ±ÛŒ Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø§Ø² Ù…ÛŒØ² Ø®Ø¯Ù…Ø§Øª Ø«Ø¨Øª Ù…ÛŒâ€ŒØ´ÙˆØ¯.', N'Ø¯Ø±Ø®ÙˆØ§Ø³ØªØŒ Ú¯Ø±Ø¯Ø´ Ú©Ø§Ø±ØŒ Ù¾ÛŒÚ¯ÛŒØ±ÛŒ', 1),
                    (N'Ú¯Ø±Ø¯Ø´ Ú©Ø§Ø± Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ ØªØ§ Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯', N'ØªØ¯Ø§Ø±Ú©Ø§Øª Ùˆ Ø®Ø±ÛŒØ¯', N'Ù…Ø±ÙˆØ± Ù…Ø±Ø§Ø­Ù„ Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ØŒ Ø§Ø³ØªØ¹Ù„Ø§Ù… Ø¨Ù‡Ø§ØŒ ØªØ£ÛŒÛŒØ¯ Ùˆ Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯.', N'Ø¯Ø±Ø®ÙˆØ§Ø³Øª Ø®Ø±ÛŒØ¯ Ø¨Ø§ÛŒØ¯ Ø´Ø§Ù…Ù„ Ø´Ø±Ø­ Ú©Ø§Ù„Ø§ ÛŒØ§ Ø®Ø¯Ù…ØªØŒ Ù…Ù‚Ø¯Ø§Ø±ØŒ ÙˆØ§Ø­Ø¯ØŒ Ø²Ù…Ø§Ù† Ù…ÙˆØ±Ø¯Ù†ÛŒØ§Ø²ØŒ Ù…Ø±Ú©Ø² Ù‡Ø²ÛŒÙ†Ù‡ Ùˆ Ù…Ø´Ø®ØµØ§Øª ÙÙ†ÛŒ Ø¨Ø§Ø´Ø¯. Ù¾Ø³ Ø§Ø² Ø¨Ø±Ø±Ø³ÛŒ Ùˆ ØªØ£ÛŒÛŒØ¯ØŒ Ø§Ø³ØªØ¹Ù„Ø§Ù… Ø¨Ù‡Ø§ Ùˆ Ù…Ù‚Ø§ÛŒØ³Ù‡ Ù¾ÛŒØ´Ù†Ù‡Ø§Ø¯Ù‡Ø§ Ø§Ù†Ø¬Ø§Ù… Ù…ÛŒâ€ŒØ´ÙˆØ¯. Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯ ØªÙ†Ù‡Ø§ Ù¾Ø³ Ø§Ø² Ø·ÛŒ Ø³Ø·Ø­ ØªØ£ÛŒÛŒØ¯ Ù…Ø¬Ø§Ø² ØµØ§Ø¯Ø± Ù…ÛŒâ€ŒØ´ÙˆØ¯ Ùˆ Ø±Ø³ÛŒØ¯ Ú©Ø§Ù„Ø§ Ùˆ ÙØ§Ú©ØªÙˆØ± ØªØ£Ù…ÛŒÙ†â€ŒÚ©Ù†Ù†Ø¯Ù‡ Ø¨Ø§ÛŒØ¯ Ø¨Ù‡ Ù‡Ù…Ø§Ù† Ø³ÙØ§Ø±Ø´ Ù…Ø±ØªØ¨Ø· Ø´ÙˆÙ†Ø¯.', N'Ø®Ø±ÛŒØ¯ØŒ Ø§Ø³ØªØ¹Ù„Ø§Ù… Ø¨Ù‡Ø§ØŒ Ø³ÙØ§Ø±Ø´ Ø®Ø±ÛŒØ¯ØŒ ØªØ£Ù…ÛŒÙ†â€ŒÚ©Ù†Ù†Ø¯Ù‡', 0),
                    (N'Ø§ØµÙˆÙ„ Ø§Ù…Ù†ÛŒØª Ø­Ø³Ø§Ø¨ Ú©Ø§Ø±Ø¨Ø±ÛŒ Ùˆ Ø§Ø·Ù„Ø§Ø¹Ø§Øª', N'Ø§Ù…Ù†ÛŒØª Ø§Ø·Ù„Ø§Ø¹Ø§Øª', N'Ù‚ÙˆØ§Ø¹Ø¯ Ù¾Ø§ÛŒÙ‡ Ø¨Ø±Ø§ÛŒ Ø­ÙØ§Ø¸Øª Ø§Ø² Ø­Ø³Ø§Ø¨ØŒ Ø±Ù…Ø² Ø¹Ø¨ÙˆØ± Ùˆ Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ø³Ø§Ø²Ù…Ø§Ù†.', N'Ø±Ù…Ø² Ø¹Ø¨ÙˆØ± Ø±Ø§ Ø¨Ø§ Ø¯ÛŒÚ¯Ø±Ø§Ù† Ø¨Ù‡ Ø§Ø´ØªØ±Ø§Ú© Ù†Ú¯Ø°Ø§Ø±ÛŒØ¯ØŒ Ø§Ø² Ø±Ù…Ø²Ù‡Ø§ÛŒ ØªÚ©Ø±Ø§Ø±ÛŒ Ø§Ø³ØªÙØ§Ø¯Ù‡ Ù†Ú©Ù†ÛŒØ¯ØŒ Ù‡Ù†Ú¯Ø§Ù… ØªØ±Ú© Ù…ÛŒØ² Ø§Ø² Ø³Ø§Ù…Ø§Ù†Ù‡ Ø®Ø§Ø±Ø¬ Ø´ÙˆÛŒØ¯ Ùˆ Ù‡Ø± Ø±Ø®Ø¯Ø§Ø¯ Ù…Ø´Ú©ÙˆÚ© Ø±Ø§ Ø¨Ù‡ Ù…Ø¯ÛŒØ± Ø³Ø§Ù…Ø§Ù†Ù‡ Ú¯Ø²Ø§Ø±Ø´ Ú©Ù†ÛŒØ¯. Ø§Ø·Ù„Ø§Ø¹Ø§Øª Ù…Ø­Ø±Ù…Ø§Ù†Ù‡ Ø±Ø§ Ø¯Ø± Ø¯Ø±Ø®ÙˆØ§Ø³Øªâ€ŒÙ‡Ø§ ÛŒØ§ Ù¾ÛŒØ§Ù…â€ŒÙ‡Ø§ÛŒÛŒ Ú©Ù‡ Ù…Ø®Ø§Ø·Ø¨ Ù…Ø¬Ø§Ø² Ù†Ø¯Ø§Ø±Ù†Ø¯ Ø¯Ø±Ø¬ Ù†Ú©Ù†ÛŒØ¯. Ø¯Ø³ØªØ±Ø³ÛŒâ€ŒÙ‡Ø§ Ø¨Ø§ÛŒØ¯ Ø¨Ø± Ø§Ø³Ø§Ø³ Ù†Ù‚Ø´ Ùˆ Ù…Ø³Ø¦ÙˆÙ„ÛŒØª Ø´ØºÙ„ÛŒ ØªØ®ØµÛŒØµ ÛŒØ§Ø¨Ù†Ø¯.', N'Ø§Ù…Ù†ÛŒØªØŒ Ø±Ù…Ø² Ø¹Ø¨ÙˆØ±ØŒ Ø¯Ø³ØªØ±Ø³ÛŒØŒ Ù…Ø­Ø±Ù…Ø§Ù†Ú¯ÛŒ', 0),
                    (N'Ø«Ø¨Øª Ùˆ Ú©Ù†ØªØ±Ù„ Ù…Ø³ØªÙ†Ø¯Ø§Øª Ù…Ø§Ù„ÛŒ Ùˆ Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒ', N'Ù…Ø§Ù„ÛŒ Ùˆ Ø­Ø³Ø§Ø¨Ø¯Ø§Ø±ÛŒ', N'Ù†Ú©Ø§Øª Ù„Ø§Ø²Ù… Ø¨Ø±Ø§ÛŒ Ø«Ø¨Øª Ø³Ù†Ø¯ Ùˆ ØªØ·Ø¨ÛŒÙ‚ Ú¯Ø²Ø§Ø±Ø´â€ŒÙ‡Ø§ÛŒ Ù…Ø§Ù„ÛŒ Ø¨Ø§ Ù…Ø³ØªÙ†Ø¯Ø§Øª Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒ.', N'Ù‡Ø± Ø«Ø¨Øª Ù…Ø§Ù„ÛŒ Ø¨Ø§ÛŒØ¯ Ø¯Ø§Ø±Ø§ÛŒ ØªØ§Ø±ÛŒØ® Ø¯ÙˆØ±Ù‡ Ù…Ø§Ù„ÛŒØŒ Ø´Ø±Ø­ Ø±ÙˆØ´Ù†ØŒ Ø­Ø³Ø§Ø¨â€ŒÙ‡Ø§ÛŒ ØµØ­ÛŒØ­ØŒ Ù…Ø±Ú©Ø² Ù‡Ø²ÛŒÙ†Ù‡ Ø¯Ø± ØµÙˆØ±Øª Ù„Ø²ÙˆÙ… Ùˆ Ù¾ÛŒÙˆØ³Øª Ù‚Ø§Ø¨Ù„ Ø±Ø¯ÛŒØ§Ø¨ÛŒ Ø¨Ø§Ø´Ø¯. Ù¾ÛŒØ´ Ø§Ø² Ù†Ù‡Ø§ÛŒÛŒâ€ŒØ³Ø§Ø²ÛŒØŒ ØªÙˆØ§Ø²Ù† Ø¨Ø¯Ù‡Ú©Ø§Ø± Ùˆ Ø¨Ø³ØªØ§Ù†Ú©Ø§Ø± Ùˆ Ø§Ø±ØªØ¨Ø§Ø· Ø³Ù†Ø¯ Ø¨Ø§ Ù…Ø¯Ø±Ú© Ø§ØµÙ„ÛŒ Ø¨Ø±Ø±Ø³ÛŒ Ø´ÙˆØ¯. Ø§Ø±Ù‚Ø§Ù… Ú¯Ø²Ø§Ø±Ø´â€ŒÙ‡Ø§ÛŒ ØªØ­Ù„ÛŒÙ„ÛŒ Ø¨Ø§ÛŒØ¯ Ø¨Ø§ ØµÙˆØ±Øªâ€ŒÙ‡Ø§ÛŒ Ù…Ø§Ù„ÛŒ Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒâ€ŒØ´Ø¯Ù‡ Ùˆ ÛŒØ§Ø¯Ø¯Ø§Ø´Øªâ€ŒÙ‡Ø§ÛŒ ØªÙˆØ¶ÛŒØ­ÛŒ ØªØ·Ø¨ÛŒÙ‚ Ø¯Ø§Ø¯Ù‡ Ø´ÙˆÙ†Ø¯Ø› Ø§Ø®ØªÙ„Ø§Ùâ€ŒÙ‡Ø§ Ø¨Ø§ÛŒØ¯ Ù…Ø³ØªÙ†Ø¯ Ùˆ Ø¨Ø±Ø±Ø³ÛŒ Ø´ÙˆÙ†Ø¯ Ùˆ Ù†Ø¨Ø§ÛŒØ¯ Ø¨Ø§ ØªØºÛŒÛŒØ± ØµÙˆØ±ÛŒ Ù…Ø§Ù†Ø¯Ù‡â€ŒÙ‡Ø§ Ù¾Ù†Ù‡Ø§Ù† Ø´ÙˆÙ†Ø¯.', N'Ù…Ø§Ù„ÛŒØŒ Ø³Ù†Ø¯ Ø­Ø³Ø§Ø¨Ø¯Ø§Ø±ÛŒØŒ Ø­Ø³Ø§Ø¨Ø±Ø³ÛŒØŒ ØªØ·Ø¨ÛŒÙ‚', 0)
                ) AS v(Title, Category, Summary, Content, Tags, IsPinned)
                WHERE NOT EXISTS (SELECT 1 FROM dbo.KnowledgeArticles AS a WHERE a.CompanyId = c.Id AND a.Title = v.Title);
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "KnowledgeArticles");
        }
    }
}
