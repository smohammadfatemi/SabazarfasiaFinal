using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.UMIMOM;

[Authorize]
public sealed class CashFlowModel(PortalDbContext db, UmiMomCashFlowService cashFlow) : PageModel
{
    [BindProperty] public CashFlowInput Input { get; set; } = new();
    public IReadOnlyList<UmiMomOrderEvaluation> Evaluations { get; private set; } = [];
    public IReadOnlyList<UmiMomCashFlowProjection> Rows { get; private set; } = [];
    public string? Notice { get; private set; }

    public sealed class CashFlowInput
    {
        public int EvaluationId { get; set; }
        public int PeriodNumber { get; set; } = 1;
        public string ScenarioCode { get; set; } = "BASE";
        public decimal CertainInflows { get; set; }
        public decimal ExpectedProbabilisticInflows { get; set; }
        public decimal Outflows { get; set; }
        public decimal DiscountRate { get; set; }
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostAddPeriodAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        Input.ScenarioCode = (Input.ScenarioCode ?? "").Trim().ToUpperInvariant();
        if (Input.EvaluationId <= 0) ModelState.AddModelError("Input.EvaluationId", "ارزیابی سفارش را انتخاب کنید.");
        if (Input.PeriodNumber < 1) ModelState.AddModelError("Input.PeriodNumber", "شماره دوره باید از یک شروع شود.");
        if (Input.ScenarioCode is not ("BASE" or "LOW" or "HIGH" or "STRESS"))
            ModelState.AddModelError("Input.ScenarioCode", "سناریوی جریان نقد معتبر نیست.");
        if (Input.CertainInflows < 0 || Input.ExpectedProbabilisticInflows < 0 || Input.Outflows < 0)
            ModelState.AddModelError(string.Empty, "دریافت‌ها و پرداخت‌ها نمی‌توانند منفی باشند.");
        if (Input.DiscountRate <= -1m)
            ModelState.AddModelError("Input.DiscountRate", "نرخ تنزیل هر دوره باید بیشتر از منفی صد درصد باشد.");

        var evaluation = await db.UmiMomOrderEvaluations.SingleOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == Input.EvaluationId, ct);
        if (evaluation is null) ModelState.AddModelError("Input.EvaluationId", "ارزیابی انتخاب‌شده یافت نشد.");

        var existing = evaluation is null ? [] : await db.UmiMomCashFlowProjections
            .Where(x => x.CompanyId == companyId && x.EvaluationId == evaluation.Id && x.ScenarioCode == Input.ScenarioCode)
            .OrderBy(x => x.PeriodNumber).ToListAsync(ct);
        if (existing.Any(x => x.PeriodNumber == Input.PeriodNumber))
            ModelState.AddModelError("Input.PeriodNumber", "برای این سناریو و دوره قبلاً جریان نقد ثبت شده است.");

        UmiMomCashFlowService.Result? result = null;
        if (ModelState.IsValid)
        {
            try
            {
                var inputs = existing.Select(x => new UmiMomCashFlowService.PeriodInput(
                    x.PeriodNumber, x.CertainInflows, x.ProbabilisticInflows, x.Outflows, x.DiscountRate))
                    .Append(new UmiMomCashFlowService.PeriodInput(Input.PeriodNumber, Input.CertainInflows,
                        Input.ExpectedProbabilisticInflows, Input.Outflows, Input.DiscountRate));
                result = cashFlow.Evaluate(inputs);
            }
            catch (ArgumentException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        if (!ModelState.IsValid || result is null || evaluation is null)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }

        foreach (var row in existing)
        {
            var calculated = result.Periods.Single(x => x.PeriodNumber == row.PeriodNumber);
            row.OpeningCash = calculated.OpeningCash;
            row.ClosingCash = calculated.ClosingCash;
            row.DiscountedNetCashFlow = calculated.DiscountedNetCashFlow;
        }

        var current = result.Periods.Single(x => x.PeriodNumber == Input.PeriodNumber);
        db.UmiMomCashFlowProjections.Add(new UmiMomCashFlowProjection
        {
            CompanyId = companyId,
            EvaluationId = evaluation.Id,
            PeriodNumber = Input.PeriodNumber,
            ScenarioCode = Input.ScenarioCode,
            OpeningCash = current.OpeningCash,
            CertainInflows = Input.CertainInflows,
            ProbabilisticInflows = Input.ExpectedProbabilisticInflows,
            Outflows = Input.Outflows,
            ClosingCash = current.ClosingCash,
            DiscountRate = Input.DiscountRate,
            DiscountedNetCashFlow = current.DiscountedNetCashFlow
        });

        if (Input.ScenarioCode == "BASE")
        {
            evaluation.NetPresentValue = result.NetPresentValue;
            evaluation.PeakCashDeficit = result.PeakCashDeficit;
            evaluation.WorkingCapitalNeed = result.WorkingCapitalNeed;
        }
        await db.SaveChangesAsync(ct);
        TempData["UmiMomCashFlowNotice"] = "جریان نقد دوره ثبت و شاخص‌های NPV و کسری نقد سناریوی پایه به‌روزرسانی شد.";
        return RedirectToPage();
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        Notice = TempData["UmiMomCashFlowNotice"] as string;
        Evaluations = await db.UmiMomOrderEvaluations.AsNoTracking()
            .Where(x => x.CompanyId == companyId).OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync(ct);
        Rows = await db.UmiMomCashFlowProjections.AsNoTracking()
            .Where(x => x.CompanyId == companyId).OrderByDescending(x => x.EvaluationId)
            .ThenBy(x => x.ScenarioCode).ThenBy(x => x.PeriodNumber).Take(500).ToListAsync(ct);
    }
}
