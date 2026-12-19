using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.UMIMOM;

[Authorize]
public sealed class FeasibilityModel(PortalDbContext db, UmiMomInvestmentCaseCalculator calculator) : PageModel
{
    [BindProperty] public CaseInput Case { get; set; } = new();
    [BindProperty] public ScenarioInput Scenario { get; set; } = new();
    [BindProperty] public PeriodInput Period { get; set; } = new();
    public IReadOnlyList<UmiMomInvestmentCase> Cases { get; private set; } = [];
    public Dictionary<int, UmiMomProjectFeasibilityService.Result> Results { get; } = [];
    public string? Notice { get; private set; }

    public sealed class CaseInput
    {
        public string CaseCode { get; set; } = "";
        public string Title { get; set; } = "";
        public string CurrencyCode { get; set; } = "IRR";
        public int HorizonPeriods { get; set; } = 5;
        public decimal DiscountRatePerPeriod { get; set; } = 0.2m;
        public decimal OpeningAvailableCash { get; set; }
        public decimal CvarConfidence { get; set; } = 0.95m;
        public string AssumptionsJson { get; set; } = "{}";
    }
    public sealed class ScenarioInput
    {
        public int InvestmentCaseId { get; set; }
        public string ScenarioCode { get; set; } = "BASE";
        public string ScenarioName { get; set; } = "سناریوی مبنا";
        public decimal Probability { get; set; } = 1m;
    }
    public sealed class PeriodInput
    {
        public long ScenarioId { get; set; }
        public int PeriodNumber { get; set; } = 1;
        public decimal Revenue { get; set; }
        public decimal VariableOperatingCost { get; set; }
        public decimal FixedOperatingCost { get; set; }
        public decimal CapitalExpenditure { get; set; }
        public decimal TaxPaid { get; set; }
        public decimal ChangeInWorkingCapital { get; set; }
        public decimal OtherNetCashFlow { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not > 0) return Forbid();
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateCaseAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Case.CaseCode = (Case.CaseCode ?? "").Trim().ToUpperInvariant();
        Case.CurrencyCode = (Case.CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (string.IsNullOrWhiteSpace(Case.CaseCode) || Case.CaseCode.Length > 40) ModelState.AddModelError("Case.CaseCode", "کد پروژه الزامی و حداکثر ۴۰ نویسه است.");
        if (string.IsNullOrWhiteSpace(Case.Title) || Case.Title.Trim().Length > 180) ModelState.AddModelError("Case.Title", "عنوان پروژه الزامی است.");
        if (Case.CurrencyCode.Length != 3) ModelState.AddModelError("Case.CurrencyCode", "کد ارز باید سه نویسه باشد.");
        if (Case.HorizonPeriods is < 2 or > 120) ModelState.AddModelError("Case.HorizonPeriods", "افق تحلیل باید بین ۲ تا ۱۲۰ دوره باشد.");
        if (Case.DiscountRatePerPeriod <= -1m || Case.DiscountRatePerPeriod > 10m) ModelState.AddModelError("Case.DiscountRatePerPeriod", "نرخ تنزیل خارج از محدوده مجاز است.");
        if (Case.OpeningAvailableCash < 0m) ModelState.AddModelError("Case.OpeningAvailableCash", "وجه نقد اولیه نمی‌تواند منفی باشد.");
        if (Case.CvarConfidence <= 0m || Case.CvarConfidence >= 1m) ModelState.AddModelError("Case.CvarConfidence", "سطح اطمینان CVaR باید بین صفر و یک باشد.");
        try { using var _ = JsonDocument.Parse(Case.AssumptionsJson); }
        catch (JsonException) { ModelState.AddModelError("Case.AssumptionsJson", "ساختار فرضیات باید JSON معتبر باشد."); }

        if (ModelState.IsValid)
        {
            var version = (await db.UmiMomInvestmentCases.Where(x => x.CompanyId == companyId && x.CaseCode == Case.CaseCode).Select(x => (int?)x.Version).MaxAsync(ct) ?? 0) + 1;
            db.UmiMomInvestmentCases.Add(new UmiMomInvestmentCase
            {
                CompanyId = companyId, CaseCode = Case.CaseCode, Title = Case.Title.Trim(),
                CurrencyCode = Case.CurrencyCode, Version = version, HorizonPeriods = Case.HorizonPeriods,
                DiscountRatePerPeriod = Case.DiscountRatePerPeriod, OpeningAvailableCash = Case.OpeningAvailableCash,
                CvarConfidence = Case.CvarConfidence, AssumptionsJson = Case.AssumptionsJson,
                CreatedByUserId = db.CurrentUserId ?? ""
            });
            await db.SaveChangesAsync(ct);
            TempData["UmiMomFeasibilityNotice"] = "نسخه جدید پرونده امکان‌سنجی ثبت شد.";
            return RedirectToPage();
        }
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAddScenarioAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Scenario.ScenarioCode = (Scenario.ScenarioCode ?? "").Trim().ToUpperInvariant();
        var parent = await db.UmiMomInvestmentCases.SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == Scenario.InvestmentCaseId, ct);
        if (parent is null) ModelState.AddModelError("Scenario.InvestmentCaseId", "پرونده انتخاب‌شده معتبر نیست.");
        if (string.IsNullOrWhiteSpace(Scenario.ScenarioCode) || Scenario.ScenarioCode.Length > 40) ModelState.AddModelError("Scenario.ScenarioCode", "کد سناریو الزامی است.");
        if (string.IsNullOrWhiteSpace(Scenario.ScenarioName) || Scenario.ScenarioName.Length > 120) ModelState.AddModelError("Scenario.ScenarioName", "نام سناریو الزامی است.");
        if (Scenario.Probability <= 0m || Scenario.Probability > 1m) ModelState.AddModelError("Scenario.Probability", "احتمال باید بیشتر از صفر و حداکثر یک باشد.");
        if (parent is not null && await db.UmiMomInvestmentScenarios.AnyAsync(x => x.CompanyId == companyId && x.InvestmentCaseId == parent.Id && x.ScenarioCode == Scenario.ScenarioCode, ct))
            ModelState.AddModelError("Scenario.ScenarioCode", "کد سناریو در این نسخه تکراری است.");
        if (ModelState.IsValid && parent is not null)
        {
            db.UmiMomInvestmentScenarios.Add(new UmiMomInvestmentScenario { CompanyId = companyId, InvestmentCaseId = parent.Id, ScenarioCode = Scenario.ScenarioCode, ScenarioName = Scenario.ScenarioName.Trim(), Probability = Scenario.Probability });
            await db.SaveChangesAsync(ct);
            TempData["UmiMomFeasibilityNotice"] = "سناریو ثبت شد؛ مجموع احتمال‌ها هنگام محاسبه کنترل می‌شود.";
            return RedirectToPage();
        }
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAddPeriodAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var scenario = await db.UmiMomInvestmentScenarios.Include(x => x.InvestmentCase)
            .SingleOrDefaultAsync(x => x.CompanyId == companyId && x.Id == Period.ScenarioId, ct);
        if (scenario is null) ModelState.AddModelError("Period.ScenarioId", "سناریوی انتخاب‌شده معتبر نیست.");
        if (Period.PeriodNumber < 1 || (scenario is not null && Period.PeriodNumber > scenario.InvestmentCase!.HorizonPeriods))
            ModelState.AddModelError("Period.PeriodNumber", "شماره دوره خارج از افق تحلیل است.");
        if (new[] { Period.Revenue, Period.VariableOperatingCost, Period.FixedOperatingCost, Period.CapitalExpenditure, Period.TaxPaid }.Any(x => x < 0m))
            ModelState.AddModelError(string.Empty, "درآمد، هزینه‌ها، سرمایه‌گذاری و مالیات نمی‌توانند منفی باشند.");
        if (scenario is not null && await db.UmiMomInvestmentPeriods.AnyAsync(x => x.CompanyId == companyId && x.ScenarioId == scenario.Id && x.PeriodNumber == Period.PeriodNumber, ct))
            ModelState.AddModelError("Period.PeriodNumber", "برای این دوره قبلاً اطلاعات ثبت شده است.");
        if (ModelState.IsValid && scenario is not null)
        {
            db.UmiMomInvestmentPeriods.Add(new UmiMomInvestmentPeriod
            {
                CompanyId = companyId, ScenarioId = scenario.Id, PeriodNumber = Period.PeriodNumber,
                Revenue = Period.Revenue, VariableOperatingCost = Period.VariableOperatingCost,
                FixedOperatingCost = Period.FixedOperatingCost, CapitalExpenditure = Period.CapitalExpenditure,
                TaxPaid = Period.TaxPaid, ChangeInWorkingCapital = Period.ChangeInWorkingCapital,
                OtherNetCashFlow = Period.OtherNetCashFlow
            });
            await db.SaveChangesAsync(ct);
            TempData["UmiMomFeasibilityNotice"] = "دوره مالی سناریو ثبت شد.";
            return RedirectToPage();
        }
        await LoadAsync(ct);
        return Page();
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        Notice = TempData["UmiMomFeasibilityNotice"] as string;
        Cases = await db.UmiMomInvestmentCases.AsNoTracking()
            .Include(x => x.Scenarios).ThenInclude(x => x.Periods)
            .OrderByDescending(x => x.CreatedAtUtc).Take(50).ToListAsync(ct);
        foreach (var item in Cases)
        {
            try { Results[item.Id] = calculator.Evaluate(item); }
            catch (ArgumentException) { }
        }
    }
}
