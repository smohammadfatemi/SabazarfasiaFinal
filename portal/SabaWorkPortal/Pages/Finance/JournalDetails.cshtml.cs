using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class JournalDetailsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public FinanceJournal Journal { get; private set; } = null!;
    public IReadOnlyList<JournalDetailLineRow> Lines { get; private set; } = [];

    public sealed record JournalDetailLineRow(
        int LineNumber,
        string AccountCode,
        string AccountName,
        string? Description,
        string CurrencyCode,
        decimal ExchangeRate,
        decimal Debit,
        decimal Credit,
        int? CostCenterId,
        int? ProjectId);

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        if (id <= 0) return NotFound();
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken)) return Forbid();
        if (companyScope.CompanyId is not > 0 and not int) return Forbid();
        var companyId = companyScope.CompanyId.Value;

        Journal = await db.FinanceJournals.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken)
            ?? null!;
        if (Journal is null) return NotFound();

        Lines = await (
            from line in db.FinanceJournalLines.AsNoTracking()
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, AccountId = line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && account.CompanyId == companyId
                && line.JournalId == Journal.Id
            orderby line.LineNumber
            select new JournalDetailLineRow(
                line.LineNumber, account.Code, account.Name, line.Description,
                line.CurrencyCode, line.ExchangeRate, line.Debit, line.Credit,
                line.CostCenterId, line.ProjectId)).ToListAsync(cancellationToken);

        return Page();
    }
}
