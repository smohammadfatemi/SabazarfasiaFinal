using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;
using SabaWorkPortal.Data;

#nullable disable

namespace SabaWorkPortal.Data.Migrations;

[DbContext(typeof(PortalDbContext))]
[Migration("20261231140000_AddForeignExportExchangeCommitments")]
public sealed class AddForeignExportExchangeCommitments : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ForeignExportExchangeCommitments",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                ForeignExportOrderId = table.Column<int>(type: "int", nullable: false),
                CommitmentNumber = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: false),
                CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                RequiredAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                DueDate = table.Column<DateOnly>(type: "date", nullable: true),
                ObligationBasis = table.Column<string>(type: "nvarchar(80)", maxLength: 80, nullable: false),
                ObligationPercent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                Status = table.Column<int>(type: "int", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                UpdatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportExchangeCommitments", x => x.Id);
                table.UniqueConstraint("AK_ForeignExportExchangeCommitments_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey(
                    name: "FK_ForeignExportExchangeCommitments_ForeignExportOrders_CompanyId_ForeignExportOrderId",
                    columns: x => new { x.CompanyId, x.ForeignExportOrderId },
                    principalTable: "ForeignExportOrders",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_ForeignExportExchangeCommitments_Amount", "[RequiredAmount] > 0");
                table.CheckConstraint("CK_ForeignExportExchangeCommitments_Currency", "LEN([CurrencyCode]) = 3");
                table.CheckConstraint("CK_ForeignExportExchangeCommitments_Percent", "[ObligationPercent] IS NULL OR ([ObligationPercent] > 0 AND [ObligationPercent] <= 100)");
                table.CheckConstraint("CK_ForeignExportExchangeCommitments_Status", "[Status] BETWEEN 0 AND 3");
            });

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeCommitments_CompanyId_CommitmentNumber",
            table: "ForeignExportExchangeCommitments",
            columns: new[] { "CompanyId", "CommitmentNumber" },
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeCommitments_CompanyId_ForeignExportOrderId_Status",
            table: "ForeignExportExchangeCommitments",
            columns: new[] { "CompanyId", "ForeignExportOrderId", "Status" });

        migrationBuilder.CreateTable(
            name: "ForeignExportExchangeAllocations",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false).Annotation("SqlServer:Identity", "1, 1"),
                CompanyId = table.Column<int>(type: "int", nullable: false),
                CommitmentId = table.Column<int>(type: "int", nullable: false),
                ReceiptDocumentId = table.Column<int>(type: "int", nullable: false),
                ExchangeRateId = table.Column<int>(type: "int", nullable: false),
                AllocatedAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                BankFeeAmount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                RateToBaseSnapshot = table.Column<decimal>(type: "decimal(19,8)", precision: 19, scale: 8, nullable: false),
                BaseAmountSnapshot = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                Notes = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                AllocatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ForeignExportExchangeAllocations", x => x.Id);
                table.UniqueConstraint("AK_ForeignExportExchangeAllocations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                table.ForeignKey(
                    name: "FK_ForeignExportExchangeAllocations_ForeignExportExchangeCommitments_CompanyId_CommitmentId",
                    columns: x => new { x.CompanyId, x.CommitmentId },
                    principalTable: "ForeignExportExchangeCommitments",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ForeignExportExchangeAllocations_FinancePaymentDocuments_CompanyId_ReceiptDocumentId",
                    columns: x => new { x.CompanyId, x.ReceiptDocumentId },
                    principalTable: "FinancePaymentDocuments",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_ForeignExportExchangeAllocations_FinanceExchangeRates_CompanyId_ExchangeRateId",
                    columns: x => new { x.CompanyId, x.ExchangeRateId },
                    principalTable: "FinanceExchangeRates",
                    principalColumns: new[] { "CompanyId", "Id" },
                    onDelete: ReferentialAction.Restrict);
                table.CheckConstraint("CK_ForeignExportExchangeAllocations_Amounts", "[AllocatedAmount] > 0 AND [BankFeeAmount] >= 0 AND [BankFeeAmount] <= [AllocatedAmount] AND [RateToBaseSnapshot] > 0 AND [BaseAmountSnapshot] > 0");
            });

        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_CommitmentId_ReceiptDocumentId",
            table: "ForeignExportExchangeAllocations",
            columns: new[] { "CompanyId", "CommitmentId", "ReceiptDocumentId" },
            unique: true);
        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_ReceiptDocumentId",
            table: "ForeignExportExchangeAllocations",
            columns: new[] { "CompanyId", "ReceiptDocumentId" });
        migrationBuilder.CreateIndex(
            name: "IX_ForeignExportExchangeAllocations_CompanyId_ExchangeRateId",
            table: "ForeignExportExchangeAllocations",
            columns: new[] { "CompanyId", "ExchangeRateId" });
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(name: "ForeignExportExchangeAllocations");
        migrationBuilder.DropTable(name: "ForeignExportExchangeCommitments");
    }
}
