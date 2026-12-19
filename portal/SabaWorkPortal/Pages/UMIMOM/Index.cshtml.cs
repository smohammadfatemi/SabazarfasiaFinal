using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Pages.UMIMOM;

[Authorize]
public sealed class IndexModel(PortalDbContext db, UmiMomEconomicEvaluationService economics) : PageModel
{
    public int OpportunityAssessmentCount { get; private set; }
    public int EvaluationCount { get; private set; }
    public int PendingApprovalCount { get; private set; }
    public IReadOnlyList<UmiMomOrderEvaluation> RecentEvaluations { get; private set; } = [];

    [BindProperty] public EvaluationInput Input { get; set; } = new();

    public sealed class EvaluationInput
    {
        [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "IRR";
        [Range(typeof(decimal), "0.01", "9999999999999999")] public decimal Revenue { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal MaterialCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal LaborCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal EnergyCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal OtherVariableCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal AttributableFixedCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal OpportunityCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal FinanceCost { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal ExpectedRiskLoss { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal SharedOverheadDisclosure { get; set; }
        [Range(typeof(decimal), "0.0001", "9999999999999999")] public decimal Quantity { get; set; } = 1;
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostEvaluateAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        if (!ModelState.IsValid) { await LoadAsync(ct); return Page(); }

        var result = economics.Evaluate(new(Input.Revenue, Input.MaterialCost, Input.LaborCost,
            Input.EnergyCost, Input.OtherVariableCost, Input.AttributableFixedCost,
            Input.OpportunityCost, Input.FinanceCost, Input.ExpectedRiskLoss, Input.SharedOverheadDisclosure, Input.Quantity,
            null, null, null));

        db.UmiMomOrderEvaluations.Add(new UmiMomOrderEvaluation
        {
            CompanyId = companyId,
            EvaluationCode = $"UMI-{Guid.NewGuid():N}"[..12].ToUpperInvariant(),
            CurrencyCode = Input.CurrencyCode.Trim().ToUpperInvariant(),
            Revenue = Input.Revenue,
            VariableMaterialCost = Input.MaterialCost,
            VariableLaborCost = Input.LaborCost,
            VariableEnergyCost = Input.EnergyCost,
            OtherVariableCost = Input.OtherVariableCost,
            AttributableFixedCost = Input.AttributableFixedCost,
            OpportunityCost = Input.OpportunityCost,
            IncrementalFinanceCost = Input.FinanceCost,
            ExpectedRiskLoss = Input.ExpectedRiskLoss,
            SharedOverheadDisclosure = Input.SharedOverheadDisclosure,
            ContributionMargin = result.ContributionMargin,
            IncrementalNetValue = result.IncrementalNetValue,
            BreakEvenQuantity = result.BreakEvenQuantity,
            MarginOfSafetyPercent = result.MarginOfSafetyPercent,
            NetPresentValue = result.NetPresentValue,
            PeakCashDeficit = result.PeakCashDeficit,
            WorkingCapitalNeed = result.WorkingCapitalNeed,
            Status = UmiMomEvaluationStatus.Evaluated,
            ModelVersion = "UMI-MOM-ECO-0.1",
            AssumptionsJson = System.Text.Json.JsonSerializer.Serialize(new { Input.Quantity, SharedOverheadTreatment = "Disclosed; not deducted unless incremental and attributable." }),
            CreatedByUserId = db.CurrentUserId ?? "",
            CreatedAtUtc = DateTime.UtcNow,
            EvaluatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["UmiMomNotice"] = "ارزیابی اقتصادی ذخیره شد؛ این نتیجه هنوز تأیید مدیریتی یا مجوز پذیرش سفارش نیست.";
        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        OpportunityAssessmentCount = await db.UmiMomOpportunityAssessments.CountAsync(ct);
        EvaluationCount = await db.UmiMomOrderEvaluations.CountAsync(ct);
        PendingApprovalCount = await db.UmiMomOrderEvaluations.CountAsync(x => x.Status == UmiMomEvaluationStatus.AwaitingApproval, ct);
        RecentEvaluations = await db.UmiMomOrderEvaluations.AsNoTracking().OrderByDescending(x => x.CreatedAtUtc).Take(12).ToListAsync(ct);
    }
}
