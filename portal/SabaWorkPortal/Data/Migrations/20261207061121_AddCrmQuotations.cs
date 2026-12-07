using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCrmQuotations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CrmQuotations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    PriceRequestId = table.Column<int>(type: "int", nullable: true),
                    CustomerId = table.Column<int>(type: "int", nullable: false),
                    DocumentNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    RevisionNumber = table.Column<int>(type: "int", nullable: false),
                    SupersedesQuotationId = table.Column<int>(type: "int", nullable: true),
                    BuyerContact = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: false),
                    OwnerUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IssueDateUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ValidUntilUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ProductionLeadTimeDays = table.Column<int>(type: "int", nullable: true),
                    PaymentTerms = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    DeliveryTerms = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    CommercialNotes = table.Column<string>(type: "nvarchar(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Subtotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    DiscountTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FeesTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    GrandTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotations", x => x.Id);
                    table.UniqueConstraint("AK_CrmQuotations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_CrmQuotations_CrmCustomers_CompanyId_CustomerId",
                        columns: x => new { x.CompanyId, x.CustomerId },
                        principalTable: "CrmCustomers",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmQuotations_CrmPriceRequests_CompanyId_PriceRequestId",
                        columns: x => new { x.CompanyId, x.PriceRequestId },
                        principalTable: "CrmPriceRequests",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmQuotations_CrmQuotations_CompanyId_SupersedesQuotationId",
                        columns: x => new { x.CompanyId, x.SupersedesQuotationId },
                        principalTable: "CrmQuotations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationApprovals",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    ApprovalType = table.Column<int>(type: "int", nullable: false),
                    Decision = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Comment = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationApprovals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmQuotationApprovals_CrmQuotations_CompanyId_QuotationId",
                        columns: x => new { x.CompanyId, x.QuotationId },
                        principalTable: "CrmQuotations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationAuditEvents",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    ActorUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ActionKey = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: true),
                    RevisionNumber = table.Column<int>(type: "int", nullable: false),
                    OccurredAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    Details = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationAuditEvents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmQuotationAuditEvents_CrmQuotations_CompanyId_QuotationId",
                        columns: x => new { x.CompanyId, x.QuotationId },
                        principalTable: "CrmQuotations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationLines",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    ProductGroup = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ProductCode = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ProductNameSnapshot = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitPrice = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DiscountAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    TaxAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    FeesAmount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    LineTotal = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationLines", x => x.Id);
                    table.UniqueConstraint("AK_CrmQuotationLines_CompanyId_QuotationId_Id", x => new { x.CompanyId, x.QuotationId, x.Id });
                    table.ForeignKey(
                        name: "FK_CrmQuotationLines_CrmQuotations_CompanyId_QuotationId",
                        columns: x => new { x.CompanyId, x.QuotationId },
                        principalTable: "CrmQuotations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CrmQuotationLines_CrmQuotations_QuotationId",
                        column: x => x.QuotationId,
                        principalTable: "CrmQuotations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CrmQuotationTechnicalSpecifications",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    QuotationId = table.Column<int>(type: "int", nullable: false),
                    QuotationLineId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Unit = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    DisplayOrder = table.Column<int>(type: "int", nullable: false),
                    SourceNote = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CrmQuotationTechnicalSpecifications", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CrmQuotationTechnicalSpecifications_CrmQuotationLines_CompanyId_QuotationId_QuotationLineId",
                        columns: x => new { x.CompanyId, x.QuotationId, x.QuotationLineId },
                        principalTable: "CrmQuotationLines",
                        principalColumns: new[] { "CompanyId", "QuotationId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CrmQuotationTechnicalSpecifications_CrmQuotations_CompanyId_QuotationId",
                        columns: x => new { x.CompanyId, x.QuotationId },
                        principalTable: "CrmQuotations",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationApprovals_CompanyId_QuotationId_ApprovalType",
                table: "CrmQuotationApprovals",
                columns: new[] { "CompanyId", "QuotationId", "ApprovalType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationAuditEvents_CompanyId_QuotationId_OccurredAtUtc",
                table: "CrmQuotationAuditEvents",
                columns: new[] { "CompanyId", "QuotationId", "OccurredAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationLines_CompanyId_QuotationId_LineNumber",
                table: "CrmQuotationLines",
                columns: new[] { "CompanyId", "QuotationId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationLines_QuotationId",
                table: "CrmQuotationLines",
                column: "QuotationId");

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_CompanyId_CustomerId",
                table: "CrmQuotations",
                columns: new[] { "CompanyId", "CustomerId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_CompanyId_DocumentNumber_RevisionNumber",
                table: "CrmQuotations",
                columns: new[] { "CompanyId", "DocumentNumber", "RevisionNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_CompanyId_PriceRequestId",
                table: "CrmQuotations",
                columns: new[] { "CompanyId", "PriceRequestId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_CompanyId_Status_IssueDateUtc",
                table: "CrmQuotations",
                columns: new[] { "CompanyId", "Status", "IssueDateUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotations_CompanyId_SupersedesQuotationId",
                table: "CrmQuotations",
                columns: new[] { "CompanyId", "SupersedesQuotationId" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationTechnicalSpecifications_CompanyId_QuotationId_DisplayOrder",
                table: "CrmQuotationTechnicalSpecifications",
                columns: new[] { "CompanyId", "QuotationId", "DisplayOrder" });

            migrationBuilder.CreateIndex(
                name: "IX_CrmQuotationTechnicalSpecifications_CompanyId_QuotationId_QuotationLineId",
                table: "CrmQuotationTechnicalSpecifications",
                columns: new[] { "CompanyId", "QuotationId", "QuotationLineId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CrmQuotationApprovals");

            migrationBuilder.DropTable(
                name: "CrmQuotationAuditEvents");

            migrationBuilder.DropTable(
                name: "CrmQuotationTechnicalSpecifications");

            migrationBuilder.DropTable(
                name: "CrmQuotationLines");

            migrationBuilder.DropTable(
                name: "CrmQuotations");
        }
    }
}
