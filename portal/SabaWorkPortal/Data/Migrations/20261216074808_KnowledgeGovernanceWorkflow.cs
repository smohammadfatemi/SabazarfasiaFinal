using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

public partial class KnowledgeGovernanceWorkflow : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(name: "AccessLevel", table: "KnowledgeArticles", type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Company");
        migrationBuilder.AddColumn<string>(name: "AllowedGroupIdsCsv", table: "KnowledgeArticles", type: "nvarchar(500)", maxLength: 500, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<string>(name: "AllowedRolesCsv", table: "KnowledgeArticles", type: "nvarchar(500)", maxLength: 500, nullable: false, defaultValue: "");
        migrationBuilder.AddColumn<DateTime>(name: "ApprovedAtUtc", table: "KnowledgeArticles", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<string>(name: "ApprovedByUserId", table: "KnowledgeArticles", type: "nvarchar(450)", maxLength: 450, nullable: true);
        migrationBuilder.AddColumn<int>(name: "CategoryId", table: "KnowledgeArticles", type: "int", nullable: true);
        migrationBuilder.AddColumn<int>(name: "CurrentApprovalStep", table: "KnowledgeArticles", type: "int", nullable: false, defaultValue: 0);
        migrationBuilder.AddColumn<DateTime>(name: "EffectiveFromUtc", table: "KnowledgeArticles", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "EffectiveToUtc", table: "KnowledgeArticles", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<string>(name: "OwnerUserId", table: "KnowledgeArticles", type: "nvarchar(450)", maxLength: 450, nullable: true);
        migrationBuilder.AddColumn<DateTime>(name: "ReviewDueAtUtc", table: "KnowledgeArticles", type: "datetime2", nullable: true);
        migrationBuilder.AddColumn<string>(name: "Status", table: "KnowledgeArticles", type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Draft");
        migrationBuilder.AddColumn<int>(name: "TemplateId", table: "KnowledgeArticles", type: "int", nullable: true);
        migrationBuilder.AddColumn<int>(name: "Version", table: "KnowledgeArticles", type: "int", nullable: false, defaultValue: 1);

        migrationBuilder.CreateTable(
            name: "KnowledgeTemplates",
            columns: table => new
            {
                Id = table.Column<int>(type: "int").Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: true),
                Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40),
                NameFa = table.Column<string>(type: "nvarchar(120)", maxLength: 120),
                NameEn = table.Column<string>(type: "nvarchar(120)", maxLength: 120),
                DescriptionFa = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000),
                DescriptionEn = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000),
                RequiredHeadingsFaJson = table.Column<string>(type: "nvarchar(max)"),
                RequiredHeadingsEnJson = table.Column<string>(type: "nvarchar(max)"),
                Version = table.Column<int>(type: "int", nullable: false, defaultValue: 1),
                IsSystemTemplate = table.Column<bool>(type: "bit"),
                IsActive = table.Column<bool>(type: "bit"),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2")
            },
            constraints: table => table.PrimaryKey("PK_KnowledgeTemplates", x => x.Id));

        migrationBuilder.CreateTable(
            name: "KnowledgeCategories",
            columns: table => new
            {
                Id = table.Column<int>(type: "int").Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int"),
                ParentCategoryId = table.Column<int>(type: "int", nullable: true),
                Code = table.Column<string>(type: "nvarchar(40)", maxLength: 40),
                Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000),
                SortOrder = table.Column<int>(type: "int"),
                IsActive = table.Column<bool>(type: "bit"),
                DefaultAccessLevel = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Company"),
                RequiredTemplateId = table.Column<int>(type: "int", nullable: true),
                RequiresApproval = table.Column<bool>(type: "bit"),
                ReviewCycleDays = table.Column<int>(type: "int", nullable: false, defaultValue: 365),
                OwnerRole = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: true),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KnowledgeCategories", x => x.Id);
                table.ForeignKey("FK_KnowledgeCategories_KnowledgeCategories_ParentCategoryId", x => x.ParentCategoryId, "KnowledgeCategories", "Id", onDelete: ReferentialAction.Restrict);
                table.ForeignKey("FK_KnowledgeCategories_KnowledgeTemplates_RequiredTemplateId", x => x.RequiredTemplateId, "KnowledgeTemplates", "Id", onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "KnowledgeApprovalRecords",
            columns: table => new
            {
                Id = table.Column<int>(type: "int").Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int"),
                ArticleId = table.Column<int>(type: "int"),
                StepOrder = table.Column<int>(type: "int"),
                ApproverRole = table.Column<string>(type: "nvarchar(80)", maxLength: 80),
                ApproverUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                Decision = table.Column<string>(type: "nvarchar(24)", maxLength: 24, nullable: false, defaultValue: "Pending"),
                Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000),
                ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2"),
                DecidedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KnowledgeApprovalRecords", x => x.Id);
                table.ForeignKey("FK_KnowledgeApprovalRecords_KnowledgeArticles_ArticleId", x => x.ArticleId, "KnowledgeArticles", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "KnowledgeArticleVersions",
            columns: table => new
            {
                Id = table.Column<int>(type: "int").Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int"),
                ArticleId = table.Column<int>(type: "int"),
                VersionNumber = table.Column<int>(type: "int"),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200),
                CategorySnapshot = table.Column<string>(type: "nvarchar(120)", maxLength: 120),
                CategoryId = table.Column<int>(type: "int", nullable: true),
                TemplateId = table.Column<int>(type: "int", nullable: true),
                Summary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000),
                Content = table.Column<string>(type: "nvarchar(max)"),
                Tags = table.Column<string>(type: "nvarchar(500)", maxLength: 500),
                Status = table.Column<string>(type: "nvarchar(24)", maxLength: 24),
                AccessLevel = table.Column<string>(type: "nvarchar(24)", maxLength: 24),
                AllowedRolesCsv = table.Column<string>(type: "nvarchar(500)", maxLength: 500),
                AllowedGroupIdsCsv = table.Column<string>(type: "nvarchar(500)", maxLength: 500),
                ChangeSummary = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KnowledgeArticleVersions", x => x.Id);
                table.ForeignKey("FK_KnowledgeArticleVersions_KnowledgeArticles_ArticleId", x => x.ArticleId, "KnowledgeArticles", "Id", onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "KnowledgeApprovalRules",
            columns: table => new
            {
                Id = table.Column<int>(type: "int").Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int"),
                CategoryId = table.Column<int>(type: "int", nullable: true),
                StepOrder = table.Column<int>(type: "int"),
                ApproverRole = table.Column<string>(type: "nvarchar(80)", maxLength: 80),
                ApproverUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                ApproverGroupId = table.Column<int>(type: "int", nullable: true),
                IsActive = table.Column<bool>(type: "bit"),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_KnowledgeApprovalRules", x => x.Id);
                table.ForeignKey("FK_KnowledgeApprovalRules_KnowledgeCategories_CategoryId", x => x.CategoryId, "KnowledgeCategories", "Id", onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateIndex("IX_KnowledgeArticles_CategoryId", "KnowledgeArticles", "CategoryId");
        migrationBuilder.CreateIndex("IX_KnowledgeArticles_TemplateId", "KnowledgeArticles", "TemplateId");
        migrationBuilder.CreateIndex("IX_KnowledgeArticles_CompanyId_Status_CategoryId", "KnowledgeArticles", new[] { "CompanyId", "Status", "CategoryId" });

        migrationBuilder.CreateIndex("IX_KnowledgeCategories_ParentCategoryId", "KnowledgeCategories", "ParentCategoryId");
        migrationBuilder.CreateIndex("IX_KnowledgeCategories_RequiredTemplateId", "KnowledgeCategories", "RequiredTemplateId");
        migrationBuilder.CreateIndex("IX_KnowledgeCategories_CompanyId_ParentCategoryId_Code", "KnowledgeCategories", new[] { "CompanyId", "ParentCategoryId", "Code" }, unique: true);

        migrationBuilder.CreateIndex("IX_KnowledgeTemplates_CompanyId_Code_Version", "KnowledgeTemplates", new[] { "CompanyId", "Code", "Version" }, unique: true);

        migrationBuilder.CreateIndex("IX_KnowledgeApprovalRules_CategoryId", "KnowledgeApprovalRules", "CategoryId");
        migrationBuilder.CreateIndex("IX_KnowledgeApprovalRules_CompanyId_CategoryId_StepOrder", "KnowledgeApprovalRules", new[] { "CompanyId", "CategoryId", "StepOrder" });

        migrationBuilder.CreateIndex("IX_KnowledgeApprovalRecords_ArticleId", "KnowledgeApprovalRecords", "ArticleId");
        migrationBuilder.CreateIndex("IX_KnowledgeApprovalRecords_CompanyId_ArticleId_StepOrder", "KnowledgeApprovalRecords", new[] { "CompanyId", "ArticleId", "StepOrder" });

        migrationBuilder.CreateIndex("IX_KnowledgeArticleVersions_ArticleId", "KnowledgeArticleVersions", "ArticleId");
        migrationBuilder.CreateIndex("IX_KnowledgeArticleVersions_CompanyId_ArticleId_VersionNumber", "KnowledgeArticleVersions", new[] { "CompanyId", "ArticleId", "VersionNumber" }, unique: true);

        migrationBuilder.AddForeignKey("FK_KnowledgeArticles_KnowledgeCategories_CategoryId", "KnowledgeArticles", "CategoryId", "KnowledgeCategories", principalColumn: "Id", onDelete: ReferentialAction.SetNull);
        migrationBuilder.AddForeignKey("FK_KnowledgeArticles_KnowledgeTemplates_TemplateId", "KnowledgeArticles", "TemplateId", "KnowledgeTemplates", principalColumn: "Id", onDelete: ReferentialAction.SetNull);

        migrationBuilder.InsertData(
            table: "KnowledgeTemplates",
            columns: new[] { "Id", "CompanyId", "Code", "NameFa", "NameEn", "DescriptionFa", "DescriptionEn", "RequiredHeadingsFaJson", "RequiredHeadingsEnJson", "Version", "IsSystemTemplate", "IsActive", "CreatedAtUtc" },
            values: new object[,]
            {
                { 1, null, "SOP", "دستورالعمل اجرایی", "Standard Operating Procedure", "برای دستورالعمل‌های رسمی و مراحل تکرارشونده.", "For controlled procedures and repeatable work instructions.", "[\"هدف\",\"دامنه کاربرد\",\"مسئولیت‌ها\",\"پیش‌نیازها\",\"مراحل اجرا\",\"ملاحظات ایمنی و ریسک\",\"سوابق و مستندات\",\"مراجع\"]", "[\"Purpose\",\"Scope\",\"Responsibilities\",\"Prerequisites\",\"Procedure steps\",\"Safety and risks\",\"Records and documents\",\"References\"]", 1, true, true, new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
                { 2, null, "TROUBLESHOOTING", "راهنمای عیب‌یابی", "Troubleshooting Guide", "برای ثبت مسئله، علت ریشه‌ای، اقدام اصلاحی و پیشگیری.", "For symptoms, root causes, corrective action, and prevention.", "[\"نشانه‌ها\",\"دامنه اثر\",\"علت ریشه‌ای\",\"اقدام اصلاحی\",\"اقدام پیشگیرانه\",\"تجهیزات مرتبط\",\"مراجع\"]", "[\"Symptoms\",\"Impact\",\"Root cause\",\"Corrective action\",\"Preventive action\",\"Related assets\",\"References\"]", 1, true, true, new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
                { 3, null, "LESSONS_LEARNED", "درس‌آموخته", "Lessons Learned", "برای ثبت تجربه، نتیجه و اقدام قابل تکرار.", "For capturing experience, outcomes, and repeatable actions.", "[\"زمینه و شرایط\",\"مسئله یا فرصت\",\"علت و عوامل\",\"اقدام انجام‌شده\",\"نتیجه\",\"توصیه و اقدام بعدی\",\"شواهد\"]", "[\"Context\",\"Issue or opportunity\",\"Causes and factors\",\"Action taken\",\"Outcome\",\"Recommendation and next action\",\"Evidence\"]", 1, true, true, new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
                { 4, null, "BEST_PRACTICE", "تجربه موفق", "Best Practice", "برای روش‌های اثبات‌شده و قابل تعمیم.", "For proven practices that can be reused across teams.", "[\"شرایط کاربرد\",\"روش پیشنهادی\",\"مزایا\",\"پیش‌نیازها\",\"محدودیت‌ها و ریسک‌ها\",\"شاخص ارزیابی\",\"مراجع\"]", "[\"Use conditions\",\"Recommended practice\",\"Benefits\",\"Prerequisites\",\"Limitations and risks\",\"Evaluation metric\",\"References\"]", 1, true, true, new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) },
                { 5, null, "FAQ", "پرسش و پاسخ", "FAQ", "برای پاسخ‌های تأییدشده و قابل جست‌وجو.", "For approved, searchable questions and answers.", "[\"پرسش\",\"پاسخ تأییدشده\",\"موضوع مرتبط\",\"مراجع\"]", "[\"Question\",\"Approved answer\",\"Related topic\",\"References\"]", 1, true, true, new DateTime(2026, 12, 16, 0, 0, 0, DateTimeKind.Utc) }
            });

        migrationBuilder.Sql("""
            EXEC(N'UPDATE [dbo].[KnowledgeArticles]
                SET [IsPublished] = 0,
                    [Status] = N''Draft'',
                    [CurrentApprovalStep] = 0,
                    [Version] = 1,
                    [OwnerUserId] = COALESCE([OwnerUserId], [CreatedByUserId])
                WHERE [IsPublished] = 1;');
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropForeignKey("FK_KnowledgeArticles_KnowledgeCategories_CategoryId", "KnowledgeArticles");
        migrationBuilder.DropForeignKey("FK_KnowledgeArticles_KnowledgeTemplates_TemplateId", "KnowledgeArticles");

        migrationBuilder.DropTable("KnowledgeArticleVersions");
        migrationBuilder.DropTable("KnowledgeApprovalRecords");
        migrationBuilder.DropTable("KnowledgeApprovalRules");
        migrationBuilder.DropTable("KnowledgeCategories");
        migrationBuilder.DropTable("KnowledgeTemplates");

        migrationBuilder.DropIndex("IX_KnowledgeArticles_CategoryId", "KnowledgeArticles");
        migrationBuilder.DropIndex("IX_KnowledgeArticles_TemplateId", "KnowledgeArticles");
        migrationBuilder.DropIndex("IX_KnowledgeArticles_CompanyId_Status_CategoryId", "KnowledgeArticles");

        migrationBuilder.DropColumn("AccessLevel", "KnowledgeArticles");
        migrationBuilder.DropColumn("AllowedGroupIdsCsv", "KnowledgeArticles");
        migrationBuilder.DropColumn("AllowedRolesCsv", "KnowledgeArticles");
        migrationBuilder.DropColumn("ApprovedAtUtc", "KnowledgeArticles");
        migrationBuilder.DropColumn("ApprovedByUserId", "KnowledgeArticles");
        migrationBuilder.DropColumn("CategoryId", "KnowledgeArticles");
        migrationBuilder.DropColumn("CurrentApprovalStep", "KnowledgeArticles");
        migrationBuilder.DropColumn("EffectiveFromUtc", "KnowledgeArticles");
        migrationBuilder.DropColumn("EffectiveToUtc", "KnowledgeArticles");
        migrationBuilder.DropColumn("OwnerUserId", "KnowledgeArticles");
        migrationBuilder.DropColumn("ReviewDueAtUtc", "KnowledgeArticles");
        migrationBuilder.DropColumn("Status", "KnowledgeArticles");
        migrationBuilder.DropColumn("TemplateId", "KnowledgeArticles");
        migrationBuilder.DropColumn("Version", "KnowledgeArticles");
    }
}