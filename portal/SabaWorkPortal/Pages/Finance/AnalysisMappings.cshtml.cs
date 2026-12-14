using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

public sealed class AnalysisMappingsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public sealed record PeriodOption(int Id, string Code, string Name)
    {
        public string Label => string.IsNullOrWhiteSpace(Name) ? Code : $"{Name} ({Code})";
    }

    public sealed record RoleOption(int Id, string Name);
    public sealed record AccountRow(int Id, string Code, string Name, bool IsActive, IReadOnlyList<string> Roles);

    private const int PageSize = 40;

    [BindProperty(SupportsGet = true)] public int? FiscalPeriodId { get; set; }
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }
    [BindProperty(SupportsGet = true)] public bool UnmappedOnly { get; set; } = true;
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;
    [BindProperty] public int AccountId { get; set; }
    [BindProperty] public FinanceAnalysisRole Role { get; set; }
    [BindProperty, MaxLength(500)] public string? Note { get; set; }

    public IReadOnlyList<PeriodOption> FiscalPeriods { get; private set; } = [];
    public IReadOnlyList<RoleOption> Roles { get; } = Enum.GetValues<FinanceAnalysisRole>()
        .Where(RatiosModel.IsAssignableRole)
        .Select(x => new RoleOption((int)x, RatiosModel.RoleName(x))).ToArray();
    public IReadOnlyList<AccountRow> Items { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int TotalPages => Math.Max(1, (int)Math.Ceiling(TotalCount / (double)PageSize));
    public string? SelectedPeriodLabel { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var membershipRole = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync(ct);
        if (!User.IsInRole("SuperAdmin") && membershipRole is not ("CompanyAdmin" or "FinanceManager"))
            return Forbid();

        FiscalPeriods = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(p => p.CompanyId == companyId && db.FinanceJournals.Any(j =>
                j.CompanyId == companyId && j.FiscalPeriodId == p.Id && j.Status == FinanceJournalStatus.Posted))
            .OrderByDescending(p => p.StartDate)
            .Select(p => new PeriodOption(p.Id, p.Code, p.Name))
            .ToListAsync(ct);

        var selectedPeriod = FiscalPeriods.FirstOrDefault(p => p.Id == FiscalPeriodId) ?? FiscalPeriods.FirstOrDefault();
        if (selectedPeriod is null)
        {
            SelectedPeriodLabel = "دوره دارای سند قطعی یافت نشد";
            return Page();
        }

        FiscalPeriodId = selectedPeriod.Id;
        SelectedPeriodLabel = selectedPeriod.Label;

        var periodBounds = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(p => p.CompanyId == companyId && p.Id == selectedPeriod.Id)
            .Select(p => new { p.StartDate, p.EndDate }).SingleAsync(ct);

        var usedAccountIds = db.FinanceJournalLines.AsNoTracking()
            .Where(line => line.CompanyId == companyId && db.FinanceJournals.Any(j =>
                j.CompanyId == line.CompanyId && j.Id == line.JournalId
                && j.Status == FinanceJournalStatus.Posted && j.JournalDate <= periodBounds.EndDate))
            .Select(line => line.AccountId);

        var query = db.FinanceAccounts.AsNoTracking()
            .Where(a => a.CompanyId == companyId && a.IsPosting && (a.IsActive || usedAccountIds.Contains(a.Id)));

        if (UnmappedOnly)
        {
            query = query.Where(a => !db.FinanceAccountAnalysisMappings.Any(m =>
                m.CompanyId == companyId && m.AccountId == a.Id
                && m.EffectiveFrom <= periodBounds.EndDate
                && (m.EffectiveTo == null || m.EffectiveTo >= periodBounds.StartDate)));
        }

        if (!string.IsNullOrWhiteSpace(Search))
        {
            var term = Search.Trim();
            query = query.Where(a => a.Code.Contains(term) || a.Name.Contains(term));
        }

        TotalCount = await query.CountAsync(ct);
        PageNumber = Math.Clamp(PageNumber, 1, TotalPages);
        var pageAccounts = await query.OrderBy(a => a.Code)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize)
            .Select(a => new { a.Id, a.Code, a.Name, a.IsActive })
            .ToListAsync(ct);

        var pageIds = pageAccounts.Select(a => a.Id).ToArray();
        List<FinanceAccountAnalysisMapping> mappings = pageIds.Length == 0 ? new() : await db.FinanceAccountAnalysisMappings.AsNoTracking()
            .Where(m => m.CompanyId == companyId && pageIds.Contains(m.AccountId)
                && m.EffectiveFrom <= periodBounds.EndDate
                && (m.EffectiveTo == null || m.EffectiveTo >= periodBounds.StartDate))
            .ToListAsync(ct);

        Items = pageAccounts.Select(a => new AccountRow(
            a.Id, a.Code, a.Name, a.IsActive,
            mappings.Where(m => m.AccountId == a.Id)
                .Select(m => RatiosModel.RoleName(m.Role)).Distinct().OrderBy(x => x).ToArray()))
            .ToArray();

        return Page();
    }

    public async Task<IActionResult> OnPostSaveMappingAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");
        if (AccountId <= 0 || !Enum.IsDefined(Role) || !RatiosModel.IsAssignableRole(Role))
            return BadRequest();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "system";
        var membershipRole = await db.CompanyMemberships.AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync(ct);
        if (!User.IsInRole("SuperAdmin") && membershipRole is not ("CompanyAdmin" or "FinanceManager"))
            return Forbid();

        var period = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(p => p.CompanyId == companyId && p.Id == FiscalPeriodId
                && db.FinanceJournals.Any(j => j.CompanyId == companyId
                    && j.FiscalPeriodId == p.Id && j.Status == FinanceJournalStatus.Posted))
            .Select(p => new { p.StartDate, p.EndDate, p.Code })
            .SingleOrDefaultAsync(ct);
        if (period is null) return BadRequest();

        var account = await db.FinanceAccounts.SingleOrDefaultAsync(
            a => a.CompanyId == companyId && a.Id == AccountId && a.IsPosting, ct);
        if (account is null) return NotFound();

        if (!ModelState.IsValid) return BadRequest();

        var existing = await db.FinanceAccountAnalysisMappings.SingleOrDefaultAsync(m =>
            m.CompanyId == companyId && m.AccountId == AccountId
            && m.Role == Role && m.EffectiveFrom == period.StartDate, ct);
        var overlappingPrevious = await db.FinanceAccountAnalysisMappings
            .Where(m => m.CompanyId == companyId && m.AccountId == AccountId
                && m.Role == Role && m.EffectiveFrom < period.StartDate
                && (m.EffectiveTo == null || m.EffectiveTo >= period.StartDate))
            .ToListAsync(ct);
        var nextMapping = await db.FinanceAccountAnalysisMappings
            .Where(m => m.CompanyId == companyId && m.AccountId == AccountId
                && m.Role == Role && m.EffectiveFrom > period.StartDate)
            .OrderBy(m => m.EffectiveFrom).FirstOrDefaultAsync(ct);
        var nextEffectiveTo = nextMapping is null
            ? (DateOnly?)null : nextMapping.EffectiveFrom.AddDays(-1);
        var oldValue = existing is not null
            ? $"{existing.Role}; {existing.Note}; effectiveTo={existing.EffectiveTo}"
            : overlappingPrevious.Count > 0
                ? string.Join(" | ", overlappingPrevious.Select(m => $"{m.Role}; effectiveTo={m.EffectiveTo}; {m.Note}"))
                : null;
        var action = existing is null ? "Create" : "Update";
        foreach (var previous in overlappingPrevious)
        {
            previous.EffectiveTo = period.StartDate.AddDays(-1);
            previous.UpdatedByUserId = userId;
            previous.UpdatedAtUtc = DateTime.UtcNow;
        }
        if (existing is null)
        {
            existing = new FinanceAccountAnalysisMapping
            {
                CompanyId = companyId,
                AccountId = AccountId,
                Role = Role,
                EffectiveFrom = period.StartDate,
                EffectiveTo = nextEffectiveTo,
                Note = Note?.Trim(),
                CreatedByUserId = userId,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.FinanceAccountAnalysisMappings.Add(existing);
        }
        else
        {
            if (nextEffectiveTo.HasValue) existing.EffectiveTo = nextEffectiveTo;
            existing.Note = Note?.Trim();
            existing.UpdatedByUserId = userId;
            existing.UpdatedAtUtc = DateTime.UtcNow;
        }

        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = "FinanceAccountAnalysisMapping",
            EntityId = $"{AccountId}:{(int)Role}:{period.StartDate:yyyyMMdd}",
            ActionKey = action,
            PreviousValue = oldValue,
            NewValue = $"{Role}; {Note?.Trim()}",
            UserId = userId
        });

        await db.SaveChangesAsync(ct);
        TempData["SuccessMessage"] = $"نگاشت حساب {account.Code} برای دوره {period.Code} ذخیره شد.";
        return RedirectToPage(new { FiscalPeriodId, Search, UnmappedOnly, PageNumber });
    }
}
