using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Data;

public partial class PortalDbContext
{
    private void ConfigureFinanceTreasury(ModelBuilder builder)
    {
        builder.Entity<FinanceCashbox>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceCashbox>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceCashbox>().HasOne<FinanceAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.GeneralLedgerAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCashbox>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceCashTransaction>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceCashTransaction>().HasIndex(x => new { x.CompanyId, x.Number }).IsUnique();
        builder.Entity<FinanceCashTransaction>().HasIndex(x => new { x.CompanyId, x.PaymentDocumentId }).IsUnique().HasFilter("[PaymentDocumentId] IS NOT NULL");
        builder.Entity<FinanceCashTransaction>().HasOne<FinanceCashbox>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CashboxId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCashTransaction>().HasOne<FinanceCashbox>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CounterCashboxId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCashTransaction>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCashTransaction>().HasOne<FinanceJournalLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCashTransaction>().HasOne<FinancePaymentDocument>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PaymentDocumentId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCashTransaction>().ToTable(t => t.HasCheckConstraint("CK_FinanceCashTransactions_Amount_Positive", "[Amount] > 0"));
        builder.Entity<FinanceCashTransaction>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceCheckBook>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceCheckBook>().HasIndex(x => new { x.CompanyId, x.BankAccountId, x.BookNumber }).IsUnique();
        builder.Entity<FinanceCheckBook>().HasOne<FinanceBankAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BankAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCheckBook>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceCheck>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceCheck>().HasIndex(x => new { x.CompanyId, x.CheckBookId, x.CheckNumber }).IsUnique().HasFilter("[CheckBookId] IS NOT NULL");
        builder.Entity<FinanceCheck>().HasIndex(x => new { x.CompanyId, x.SayadNumber }).IsUnique().HasFilter("[SayadNumber] IS NOT NULL");
        builder.Entity<FinanceCheck>().HasIndex(x => new { x.CompanyId, x.BankAccountId, x.CheckNumber }).IsUnique().HasFilter("[CheckBookId] IS NULL AND [BankAccountId] IS NOT NULL");
        builder.Entity<FinanceCheck>().HasOne<FinanceCheckBook>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CheckBookId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCheck>().HasOne<FinanceBankAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BankAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCheck>().HasOne<FinancePaymentDocument>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PaymentDocumentId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCheck>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCheck>().ToTable(t => t.HasCheckConstraint("CK_FinanceChecks_Amount_Positive", "[Amount] > 0"));
        builder.Entity<FinanceCheck>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceCheckStatusHistory>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceCheckStatusHistory>().HasIndex(x => new { x.CompanyId, x.CheckId, x.ChangedAtUtc });
        builder.Entity<FinanceCheckStatusHistory>().HasOne<FinanceCheck>().WithMany().HasForeignKey(x => new { x.CompanyId, x.CheckId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceCheckStatusHistory>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceBankStatement>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceBankStatement>().HasIndex(x => new { x.CompanyId, x.BankAccountId, x.StatementNumber }).IsUnique();
        builder.Entity<FinanceBankStatement>().HasOne<FinanceBankAccount>().WithMany().HasForeignKey(x => new { x.CompanyId, x.BankAccountId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBankStatement>().ToTable(t => t.HasCheckConstraint("CK_FinanceBankStatements_DateRange", "[PeriodEnd] >= [PeriodStart]"));
        builder.Entity<FinanceBankStatement>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceBankStatementLine>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceBankStatementLine>().HasIndex(x => new { x.CompanyId, x.StatementId, x.LineNumber }).IsUnique();
        builder.Entity<FinanceBankStatementLine>().HasOne<FinanceBankStatement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.StatementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<FinanceBankStatementLine>().HasOne<FinanceJournal>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBankStatementLine>().HasOne<FinanceJournalLine>().WithMany().HasForeignKey(x => new { x.CompanyId, x.JournalLineId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBankStatementLine>().HasOne<FinancePaymentDocument>().WithMany().HasForeignKey(x => new { x.CompanyId, x.PaymentDocumentId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBankStatementLine>().ToTable(t => t.HasCheckConstraint("CK_FinanceBankStatementLines_OneSided", "([Debit] >= 0 AND [Credit] >= 0 AND NOT ([Debit] > 0 AND [Credit] > 0) AND ([Debit] > 0 OR [Credit] > 0))"));
        builder.Entity<FinanceBankStatementLine>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceBankReconciliation>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceBankReconciliation>().HasIndex(x => new { x.CompanyId, x.ReconciliationNumber }).IsUnique();
        builder.Entity<FinanceBankReconciliation>().HasOne<FinanceBankStatement>().WithMany().HasForeignKey(x => new { x.CompanyId, x.StatementId }).HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceBankReconciliation>().HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);
    }
}
