using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SabaWorkPortal.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceTreasuryOperationalFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "FinanceBankStatements",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    BankAccountId = table.Column<int>(type: "int", nullable: false),
                    StatementNumber = table.Column<string>(type: "nvarchar(48)", maxLength: 48, nullable: false),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    ClosingBalance = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    SourceFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: true),
                    ImportedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceBankStatements", x => x.Id);
                    table.UniqueConstraint("AK_FinanceBankStatements_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceBankStatements_DateRange", "[PeriodEnd] >= [PeriodStart]");
                    table.ForeignKey(
                        name: "FK_FinanceBankStatements_FinanceBankAccounts_CompanyId_BankAccountId",
                        columns: x => new { x.CompanyId, x.BankAccountId },
                        principalTable: "FinanceBankAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceCashboxes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                    Name = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    GeneralLedgerAccountId = table.Column<int>(type: "int", nullable: false),
                    CustodianUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceCashboxes", x => x.Id);
                    table.UniqueConstraint("AK_FinanceCashboxes_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceCashboxes_FinanceAccounts_CompanyId_GeneralLedgerAccountId",
                        columns: x => new { x.CompanyId, x.GeneralLedgerAccountId },
                        principalTable: "FinanceAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceCheckBooks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    BankAccountId = table.Column<int>(type: "int", nullable: false),
                    BookNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Series = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    StartNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    EndNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    NextNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    IssuedDate = table.Column<DateOnly>(type: "date", nullable: true),
                    BranchName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceCheckBooks", x => x.Id);
                    table.UniqueConstraint("AK_FinanceCheckBooks_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceCheckBooks_FinanceBankAccounts_CompanyId_BankAccountId",
                        columns: x => new { x.CompanyId, x.BankAccountId },
                        principalTable: "FinanceBankAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceBankReconciliations",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    StatementId = table.Column<int>(type: "int", nullable: false),
                    ReconciliationNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    StatementClosingBalance = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    BookBalance = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Difference = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CompletedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceBankReconciliations", x => x.Id);
                    table.UniqueConstraint("AK_FinanceBankReconciliations_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceBankReconciliations_FinanceBankStatements_CompanyId_StatementId",
                        columns: x => new { x.CompanyId, x.StatementId },
                        principalTable: "FinanceBankStatements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceBankStatementLines",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    StatementId = table.Column<int>(type: "int", nullable: false),
                    LineNumber = table.Column<int>(type: "int", nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ValueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ExternalReference = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    Debit = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    Credit = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    RunningBalance = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: true),
                    Status = table.Column<int>(type: "int", nullable: false),
                    JournalId = table.Column<int>(type: "int", nullable: true),
                    JournalLineId = table.Column<long>(type: "bigint", nullable: true),
                    PaymentDocumentId = table.Column<int>(type: "int", nullable: true),
                    MatchedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    MatchedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceBankStatementLines", x => x.Id);
                    table.UniqueConstraint("AK_FinanceBankStatementLines_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceBankStatementLines_OneSided", "([Debit] >= 0 AND [Credit] >= 0 AND NOT ([Debit] > 0 AND [Credit] > 0) AND ([Debit] > 0 OR [Credit] > 0))");
                    table.ForeignKey(
                        name: "FK_FinanceBankStatementLines_FinanceBankStatements_CompanyId_StatementId",
                        columns: x => new { x.CompanyId, x.StatementId },
                        principalTable: "FinanceBankStatements",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FinanceBankStatementLines_FinanceJournalLines_CompanyId_JournalLineId",
                        columns: x => new { x.CompanyId, x.JournalLineId },
                        principalTable: "FinanceJournalLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceBankStatementLines_FinanceJournals_CompanyId_JournalId",
                        columns: x => new { x.CompanyId, x.JournalId },
                        principalTable: "FinanceJournals",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceBankStatementLines_FinancePaymentDocuments_CompanyId_PaymentDocumentId",
                        columns: x => new { x.CompanyId, x.PaymentDocumentId },
                        principalTable: "FinancePaymentDocuments",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceCashTransactions",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    CashboxId = table.Column<int>(type: "int", nullable: false),
                    CounterCashboxId = table.Column<int>(type: "int", nullable: true),
                    Number = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    CounterpartyName = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    JournalId = table.Column<int>(type: "int", nullable: true),
                    JournalLineId = table.Column<long>(type: "bigint", nullable: true),
                    PaymentDocumentId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ApprovedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    PostedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    PostedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceCashTransactions", x => x.Id);
                    table.UniqueConstraint("AK_FinanceCashTransactions_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceCashTransactions_Amount_Positive", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_FinanceCashTransactions_FinanceCashboxes_CompanyId_CashboxId",
                        columns: x => new { x.CompanyId, x.CashboxId },
                        principalTable: "FinanceCashboxes",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceCashTransactions_FinanceCashboxes_CompanyId_CounterCashboxId",
                        columns: x => new { x.CompanyId, x.CounterCashboxId },
                        principalTable: "FinanceCashboxes",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceCashTransactions_FinanceJournalLines_CompanyId_JournalLineId",
                        columns: x => new { x.CompanyId, x.JournalLineId },
                        principalTable: "FinanceJournalLines",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceCashTransactions_FinanceJournals_CompanyId_JournalId",
                        columns: x => new { x.CompanyId, x.JournalId },
                        principalTable: "FinanceJournals",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceCashTransactions_FinancePaymentDocuments_CompanyId_PaymentDocumentId",
                        columns: x => new { x.CompanyId, x.PaymentDocumentId },
                        principalTable: "FinancePaymentDocuments",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceChecks",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CheckBookId = table.Column<int>(type: "int", nullable: true),
                    BankAccountId = table.Column<int>(type: "int", nullable: true),
                    PaymentDocumentId = table.Column<int>(type: "int", nullable: true),
                    CheckNumber = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: false),
                    Series = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: true),
                    SerialNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    SayadNumber = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    Amount = table.Column<decimal>(type: "decimal(19,4)", precision: 19, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "nvarchar(3)", maxLength: 3, nullable: false),
                    IssueDate = table.Column<DateOnly>(type: "date", nullable: true),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    DrawerOrPayee = table.Column<string>(type: "nvarchar(160)", maxLength: 160, nullable: true),
                    BankName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    BranchName = table.Column<string>(type: "nvarchar(120)", maxLength: 120, nullable: true),
                    BranchCode = table.Column<string>(type: "nvarchar(40)", maxLength: 40, nullable: true),
                    Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    JournalId = table.Column<int>(type: "int", nullable: true),
                    CreatedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceChecks", x => x.Id);
                    table.UniqueConstraint("AK_FinanceChecks_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.CheckConstraint("CK_FinanceChecks_Amount_Positive", "[Amount] > 0");
                    table.ForeignKey(
                        name: "FK_FinanceChecks_FinanceBankAccounts_CompanyId_BankAccountId",
                        columns: x => new { x.CompanyId, x.BankAccountId },
                        principalTable: "FinanceBankAccounts",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceChecks_FinanceCheckBooks_CompanyId_CheckBookId",
                        columns: x => new { x.CompanyId, x.CheckBookId },
                        principalTable: "FinanceCheckBooks",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceChecks_FinanceJournals_CompanyId_JournalId",
                        columns: x => new { x.CompanyId, x.JournalId },
                        principalTable: "FinanceJournals",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_FinanceChecks_FinancePaymentDocuments_CompanyId_PaymentDocumentId",
                        columns: x => new { x.CompanyId, x.PaymentDocumentId },
                        principalTable: "FinancePaymentDocuments",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinanceCheckStatusHistories",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CompanyId = table.Column<int>(type: "int", nullable: false),
                    CheckId = table.Column<int>(type: "int", nullable: false),
                    PreviousStatus = table.Column<int>(type: "int", nullable: true),
                    NewStatus = table.Column<int>(type: "int", nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    ReferenceNumber = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Reason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    ChangedByUserId = table.Column<string>(type: "nvarchar(450)", maxLength: 450, nullable: false),
                    ChangedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinanceCheckStatusHistories", x => x.Id);
                    table.UniqueConstraint("AK_FinanceCheckStatusHistories_CompanyId_Id", x => new { x.CompanyId, x.Id });
                    table.ForeignKey(
                        name: "FK_FinanceCheckStatusHistories_FinanceChecks_CompanyId_CheckId",
                        columns: x => new { x.CompanyId, x.CheckId },
                        principalTable: "FinanceChecks",
                        principalColumns: new[] { "CompanyId", "Id" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankReconciliations_CompanyId_ReconciliationNumber",
                table: "FinanceBankReconciliations",
                columns: new[] { "CompanyId", "ReconciliationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankReconciliations_CompanyId_StatementId",
                table: "FinanceBankReconciliations",
                columns: new[] { "CompanyId", "StatementId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankStatementLines_CompanyId_JournalId",
                table: "FinanceBankStatementLines",
                columns: new[] { "CompanyId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankStatementLines_CompanyId_JournalLineId",
                table: "FinanceBankStatementLines",
                columns: new[] { "CompanyId", "JournalLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankStatementLines_CompanyId_PaymentDocumentId",
                table: "FinanceBankStatementLines",
                columns: new[] { "CompanyId", "PaymentDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankStatementLines_CompanyId_StatementId_LineNumber",
                table: "FinanceBankStatementLines",
                columns: new[] { "CompanyId", "StatementId", "LineNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceBankStatements_CompanyId_BankAccountId_StatementNumber",
                table: "FinanceBankStatements",
                columns: new[] { "CompanyId", "BankAccountId", "StatementNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashboxes_CompanyId_Code",
                table: "FinanceCashboxes",
                columns: new[] { "CompanyId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashboxes_CompanyId_GeneralLedgerAccountId",
                table: "FinanceCashboxes",
                columns: new[] { "CompanyId", "GeneralLedgerAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_CashboxId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "CashboxId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_CounterCashboxId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "CounterCashboxId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_JournalId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_JournalLineId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "JournalLineId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_Number",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCashTransactions_CompanyId_PaymentDocumentId",
                table: "FinanceCashTransactions",
                columns: new[] { "CompanyId", "PaymentDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCheckBooks_CompanyId_BankAccountId_BookNumber",
                table: "FinanceCheckBooks",
                columns: new[] { "CompanyId", "BankAccountId", "BookNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_FinanceChecks_CompanyId_BankAccountId_CheckNumber",
                table: "FinanceChecks",
                columns: new[] { "CompanyId", "BankAccountId", "CheckNumber" },
                unique: true,
                filter: "[CheckBookId] IS NULL AND [BankAccountId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceChecks_CompanyId_CheckBookId_CheckNumber",
                table: "FinanceChecks",
                columns: new[] { "CompanyId", "CheckBookId", "CheckNumber" },
                unique: true,
                filter: "[CheckBookId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceChecks_CompanyId_JournalId",
                table: "FinanceChecks",
                columns: new[] { "CompanyId", "JournalId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceChecks_CompanyId_PaymentDocumentId",
                table: "FinanceChecks",
                columns: new[] { "CompanyId", "PaymentDocumentId" });

            migrationBuilder.CreateIndex(
                name: "IX_FinanceChecks_CompanyId_SayadNumber",
                table: "FinanceChecks",
                columns: new[] { "CompanyId", "SayadNumber" },
                unique: true,
                filter: "[SayadNumber] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_FinanceCheckStatusHistories_CompanyId_CheckId_ChangedAtUtc",
                table: "FinanceCheckStatusHistories",
                columns: new[] { "CompanyId", "CheckId", "ChangedAtUtc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "FinanceBankReconciliations");

            migrationBuilder.DropTable(
                name: "FinanceBankStatementLines");

            migrationBuilder.DropTable(
                name: "FinanceCashTransactions");

            migrationBuilder.DropTable(
                name: "FinanceCheckStatusHistories");

            migrationBuilder.DropTable(
                name: "FinanceBankStatements");

            migrationBuilder.DropTable(
                name: "FinanceCashboxes");

            migrationBuilder.DropTable(
                name: "FinanceChecks");

            migrationBuilder.DropTable(
                name: "FinanceCheckBooks");
        }
    }
}
