using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class BudgetsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions,
    IConfiguration configuration) : PageModel
{
    [BindProperty(SupportsGet = true)] public int SelectedBudgetId { get; set; }
    [BindProperty] public BudgetHeaderInput Header { get; set; } = new();
    [BindProperty] public BudgetLineInput Line { get; set; } = new();

    public bool CanManage { get; private set; }
    public string BaseCurrencyCode { get; private set; } = "IRR";
    public IReadOnlyList<BudgetListRow> Budgets { get; private set; } = [];
    public IReadOnlyList<SelectListItem> PeriodOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> BudgetOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CostCenterOptions { get; private set; } = [];
    public IReadOnlyList<FinanceBudgetVarianceRow> VarianceRows { get; private set; } = [];
    public FinanceBudget? SelectedBudget { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class BudgetHeaderInput
    {
        public string Code { get; set; } = "";
        public string Name { get; set; } = "";
        public int FiscalPeriodId { get; set; }
    }

    public sealed class BudgetLineInput
    {
        public int BudgetId { get; set; }
        public int AccountId { get; set; }
        public int? CostCenterId { get; set; }
        public short PeriodNumber { get; set; } = 1;
        public decimal BudgetAmount { get; set; }
        public decimal? ForecastAmount { get; set; }
        public string CurrencyCode { get; set; } = "IRR";
    }

    public sealed record BudgetListRow(int Id, string Code, string Name, int Version, string PeriodName, bool IsApproved);

    private int CompanyId => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync(ct);
        return role is "CompanyAdmin" or "FinanceManager" or "CostAccountant";
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var companyId = CompanyId;
        CanManage = await CanManageAsync(ct);
        BaseCurrencyCode = (configuration["Finance:BaseCurrency"] ?? "IRR").Trim().ToUpperInvariant();
        if (BaseCurrencyCode.Length != 3) BaseCurrencyCode = "IRR";

        PeriodOptions = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new SelectListItem(x.Name + " (" + x.Code + ")", x.Id.ToString()))
            .ToListAsync(ct);

        AccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        CostCenterOptions = await db.FinanceCostCenters.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString()))
            .ToListAsync(ct);

        Budgets = await (
            from budget in db.FinanceBudgets.AsNoTracking()
            join fiscalPeriod in db.FinanceFiscalPeriods.AsNoTracking()
                on new { budget.CompanyId, PeriodId = budget.FiscalPeriodId }
                equals new { fiscalPeriod.CompanyId, PeriodId = fiscalPeriod.Id }
            where budget.CompanyId == companyId
            orderby budget.CreatedAtUtc descending
            select new BudgetListRow(budget.Id, budget.Code, budget.Name, budget.Version, fiscalPeriod.Name, budget.IsApproved))
            .Take(100).ToListAsync(ct);

        BudgetOptions = Budgets.Where(x => !x.IsApproved)
            .Select(x => new SelectListItem($"{x.Code} · نسخه {x.Version} · {x.Name}", x.Id.ToString()))
            .ToArray();

        if (SelectedBudgetId <= 0 && Budgets.Count > 0)
            SelectedBudgetId = Budgets.FirstOrDefault(x => x.IsApproved)?.Id ?? Budgets[0].Id;

        SelectedBudget = await db.FinanceBudgets.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == SelectedBudgetId, ct);
        if (SelectedBudget is null) return;

        var period = await db.FinanceFiscalPeriods.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == SelectedBudget.FiscalPeriodId, ct);
        if (period is null) return;

        var budgetLines = await db.FinanceBudgetLines.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.BudgetId == SelectedBudget.Id)
            .OrderBy(x => x.PeriodNumber).ThenBy(x => x.AccountId)
            .ToListAsync(ct);

        if (budgetLines.Count == 0) return;

        var accountIds = budgetLines.Select(x => x.AccountId).Distinct().ToArray();
        var centerIds = budgetLines.Where(x => x.CostCenterId.HasValue).Select(x => x.CostCenterId!.Value).Distinct().ToArray();
        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && accountIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);
        var centers = await db.FinanceCostCenters.AsNoTracking()
            .Where(x => x.CompanyId == companyId && centerIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, ct);

        var posted =
            from line in db.FinanceJournalLines.AsNoTracking()
            join journal in db.FinanceJournals.AsNoTracking()
                on new { line.CompanyId, line.JournalId }
                equals new { journal.CompanyId, JournalId = journal.Id }
            join account in db.FinanceAccounts.AsNoTracking()
                on new { line.CompanyId, line.AccountId }
                equals new { account.CompanyId, AccountId = account.Id }
            where line.CompanyId == companyId && journal.CompanyId == companyId
                && account.CompanyId == companyId && journal.Status == FinanceJournalStatus.Posted
                && journal.JournalDate >= period.StartDate && journal.JournalDate <= period.EndDate
            select new
            {
                line.AccountId, account.Nature, line.CostCenterId, line.CurrencyCode,
                line.Debit, line.Credit, line.ForeignDebit, line.ForeignCredit, journal.JournalDate
            };

        var actualRows = await posted.ToListAsync(ct);
        var actuals = new List<FinanceBudgetActual>();
        foreach (var row in actualRows)
        {
            var month = 1;
            while (month <= 12 && row.JournalDate >= period.StartDate.AddMonths(month)) month++;
            if (month is < 1 or > 12) continue;

            var baseSigned = row.Nature == FinanceAccountNature.Credit
                ? row.Credit - row.Debit : row.Debit - row.Credit;
            actuals.Add(new FinanceBudgetActual(row.AccountId, row.CostCenterId, (short)month, BaseCurrencyCode, baseSigned));

            var currency = (row.CurrencyCode ?? "").Trim().ToUpperInvariant();
            if (currency.Length == 3 && currency != BaseCurrencyCode
                && (row.ForeignDebit != 0m || row.ForeignCredit != 0m))
            {
                var foreignSigned = row.Nature == FinanceAccountNature.Credit
                    ? row.ForeignCredit - row.ForeignDebit : row.ForeignDebit - row.ForeignCredit;
                actuals.Add(new FinanceBudgetActual(row.AccountId, row.CostCenterId, (short)month, currency, foreignSigned));
            }
        }

        VarianceRows = FinanceBudgetVarianceCalculator.Calculate(budgetLines, accounts, centers, actuals);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["FinanceBudgetNotice"] as string;
        Error = TempData["FinanceBudgetError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateBudgetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        Header.Code = (Header.Code ?? "").Trim();
        Header.Name = (Header.Name ?? "").Trim();
        if (Header.Code.Length is < 1 or > 32 || Header.Name.Length is < 1 or > 160 || Header.FiscalPeriodId <= 0)
            return await InvalidAsync("کد، عنوان و دوره مالی بودجه باید معتبر باشند.", ct);

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(
            x => x.CompanyId == CompanyId && x.Id == Header.FiscalPeriodId && x.Status == FinancePeriodStatus.Open, ct);
        if (period is null) return await InvalidAsync("دوره مالی انتخاب‌شده متعلق به شرکت فعال نیست.", ct);

        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var version = (await db.FinanceBudgets.Where(x => x.CompanyId == CompanyId
            && x.Code == Header.Code)
            .Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;

        var budget = new FinanceBudget
        {
            CompanyId = CompanyId, Code = Header.Code, Name = Header.Name,
            FiscalPeriodId = period.Id, Version = version, IsApproved = false,
            CreatedByUserId = UserId, CreatedAtUtc = DateTime.UtcNow
        };
        db.FinanceBudgets.Add(budget);
        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(FinanceBudget), EntityId = budget.Id.ToString(),
            ActionKey = "BudgetDraftCreated", NewValue = $"Code={budget.Code};Version={budget.Version};Period={period.Code}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinanceBudgetNotice"] = "نسخه پیش‌نویس بودجه ایجاد شد؛ ردیف‌های بودجه را ثبت کنید.";
        return RedirectToPage(new { SelectedBudgetId = budget.Id });
    }

    public async Task<IActionResult> OnPostAddLineAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        Line.CurrencyCode = (Line.CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (Line.BudgetId <= 0 || Line.AccountId <= 0 || Line.PeriodNumber is < 1 or > 12
            || Line.BudgetAmount < 0m || Line.BudgetAmount > 999999999999999m
            || (Line.ForecastAmount is < 0m) || Line.CurrencyCode.Length != 3 || !Line.CurrencyCode.All(char.IsAsciiLetter))
            return await InvalidAsync("اطلاعات ردیف بودجه معتبر نیست.", ct);

        var budget = await db.FinanceBudgets.SingleOrDefaultAsync(
            x => x.CompanyId == CompanyId && x.Id == Line.BudgetId && !x.IsApproved, ct);
        if (budget is null) return await InvalidAsync("بودجه انتخاب‌شده وجود ندارد یا قبلاً تأیید شده است.", ct);

        var budgetPeriod = await db.FinanceFiscalPeriods.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == budget.FiscalPeriodId && x.Status == FinancePeriodStatus.Open, ct);
        if (budgetPeriod is null) return await InvalidAsync("دوره مالی بودجه باز نیست.", ct);

        if (Line.CurrencyCode != BaseCurrencyCode && !await db.FinanceExchangeRates.AnyAsync(
            x => x.CompanyId == CompanyId && x.CurrencyCode == Line.CurrencyCode
                && x.IsApproved && x.EffectiveDate <= budgetPeriod.StartDate, ct))
            return await InvalidAsync("برای ارز بودجه، نرخ مصوب در تاریخ شروع دوره وجود ندارد.", ct);

        var account = await db.FinanceAccounts.SingleOrDefaultAsync(
            x => x.CompanyId == CompanyId && x.Id == Line.AccountId && x.IsActive && x.IsPosting, ct);
        if (account is null) return await InvalidAsync("حساب انتخاب‌شده فعال و ثبت‌پذیر نیست.", ct);

        if (Line.CostCenterId is int centerId && !await db.FinanceCostCenters.AnyAsync(
            x => x.CompanyId == CompanyId && x.Id == centerId && x.IsActive, ct))
            return await InvalidAsync("مرکز هزینه انتخاب‌شده معتبر نیست.", ct);

        if (await db.FinanceBudgetLines.AnyAsync(x => x.CompanyId == CompanyId && x.BudgetId == budget.Id
            && x.AccountId == Line.AccountId && x.CostCenterId == Line.CostCenterId
            && x.PeriodNumber == Line.PeriodNumber, ct))
            return await InvalidAsync("برای این حساب، مرکز هزینه و ماه مالی قبلاً ردیف بودجه ثبت شده است.", ct);

        var row = new FinanceBudgetLine
        {
            CompanyId = CompanyId, BudgetId = budget.Id, AccountId = account.Id,
            CostCenterId = Line.CostCenterId, PeriodNumber = Line.PeriodNumber,
            BudgetAmount = decimal.Round(Line.BudgetAmount, 4, MidpointRounding.AwayFromZero),
            ForecastAmount = Line.ForecastAmount.HasValue ? decimal.Round(Line.ForecastAmount.Value, 4, MidpointRounding.AwayFromZero) : null,
            CurrencyCode = Line.CurrencyCode
        };
        db.FinanceBudgetLines.Add(row);
        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(FinanceBudgetLine), EntityId = row.Id.ToString(),
            ActionKey = "BudgetLineCreated", NewValue = $"Budget={budget.Id};Account={account.Code};Period={row.PeriodNumber};Amount={row.BudgetAmount};Currency={row.CurrencyCode}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceBudgetNotice"] = "ردیف بودجه ثبت شد.";
        return RedirectToPage(new { SelectedBudgetId = budget.Id });
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var budget = await db.FinanceBudgets.SingleOrDefaultAsync(x => x.CompanyId == CompanyId && x.Id == id, ct);
        if (budget is null) return NotFound();
        if (budget.IsApproved) return BadRequest("این نسخه بودجه قبلاً تأیید شده است.");
        if (!await db.FinanceFiscalPeriods.AnyAsync(x => x.CompanyId == CompanyId && x.Id == budget.FiscalPeriodId && x.Status == FinancePeriodStatus.Open, ct))
            return BadRequest("دوره مالی بودجه بسته شده است و امکان تأیید این نسخه وجود ندارد.");
        if (!SabaWorkPortal.Services.FinanceApprovalPolicy.IsIndependentApprover(budget.CreatedByUserId, UserId))
            return BadRequest("تأیید بودجه توسط ایجادکننده آن مجاز نیست؛ تأییدکننده دیگری باید آن را بررسی کند.");
        if (!await db.FinanceBudgetLines.AnyAsync(x => x.CompanyId == CompanyId && x.BudgetId == id, ct))
            return BadRequest("بودجه بدون ردیف قابل تأیید نیست.");

        await using var tx = await db.Database.BeginTransactionAsync(ct);
        budget.IsApproved = true;
        budget.ApprovedByUserId = UserId;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = CompanyId, EntityType = nameof(FinanceBudget), EntityId = id.ToString(),
            ActionKey = "BudgetApproved", UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        TempData["FinanceBudgetNotice"] = "بودجه تأیید شد و نسخه آن قفل گردید.";
        return RedirectToPage(new { SelectedBudgetId = id });
    }

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        TempData["FinanceBudgetError"] = message;
        await LoadAsync(ct);
        return Page();
    }
}
