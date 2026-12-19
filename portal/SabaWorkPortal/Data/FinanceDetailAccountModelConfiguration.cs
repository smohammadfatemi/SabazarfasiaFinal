using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Data;

public partial class PortalDbContext
{
    private void ConfigureFinanceDetails(ModelBuilder builder)
    {
        builder.Entity<FinanceDetailAccount>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceDetailAccount>().HasIndex(x => new { x.CompanyId, x.Code }).IsUnique();
        builder.Entity<FinanceDetailAccount>().ToTable(t =>
            t.HasCheckConstraint("CK_FinanceDetailAccounts_Level", "[Level] BETWEEN 1 AND 8"));
        builder.Entity<FinanceDetailAccount>().HasOne<FinanceDetailAccount>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.ParentDetailAccountId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceDetailAccount>()
            .HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceAccountDetailMapping>().HasAlternateKey(x => new { x.CompanyId, x.Id });
        builder.Entity<FinanceAccountDetailMapping>().HasIndex(x =>
            new { x.CompanyId, x.FiscalPeriodId, x.AccountId, x.DetailAccountId }).IsUnique();
        builder.Entity<FinanceAccountDetailMapping>().HasOne<FinanceFiscalPeriod>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.FiscalPeriodId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAccountDetailMapping>().HasOne<FinanceAccount>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.AccountId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAccountDetailMapping>().HasOne<FinanceDetailAccount>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.DetailAccountId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<FinanceAccountDetailMapping>()
            .HasQueryFilter(x => CurrentCompanyId != null && x.CompanyId == CurrentCompanyId);

        builder.Entity<FinanceJournalLine>().HasOne<FinanceDetailAccount>().WithMany()
            .HasForeignKey(x => new { x.CompanyId, x.DetailAccountId })
            .HasPrincipalKey(x => new { x.CompanyId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }
}
