using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class OpportunitiesModel(PortalDbContext db) : PageModel
{
    public sealed record CustomerOption(int Id, string Name, string Organization);
    public sealed record OpportunityRow(int Id, int CustomerId, string Title, string CustomerName, string Organization,
        decimal? Amount, string? CurrencyCode, int ProbabilityPercent, CrmOpportunityStage Stage,
        DateTime? ExpectedCloseAtUtc, string OwnerName, string Source, string Competitor);
    public IReadOnlyList<CustomerOption> Customers { get; private set; } = [];
    public IReadOnlyList<OpportunityRow> Opportunities { get; private set; } = [];
    public IReadOnlyDictionary<CrmOpportunityStage, int> StageCounts { get; private set; } = new Dictionary<CrmOpportunityStage, int>();
    public decimal WeightedPipelineValue { get; private set; }
    public int OpenOpportunityCount { get; private set; }
    public CrmOpportunityStage? StageFilter { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    [BindProperty] public int CustomerId { get; set; }
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public decimal? Amount { get; set; }
    [BindProperty] public string CurrencyCode { get; set; } = "IRR";
    [BindProperty] public int ProbabilityPercent { get; set; } = 25;
    [BindProperty] public CrmOpportunityStage InitialStage { get; set; } = CrmOpportunityStage.Qualification;
    [BindProperty] public DateTime? ExpectedCloseAt { get; set; }
    [BindProperty] public string Source { get; set; } = "";
    [BindProperty] public string Competitor { get; set; } = "";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private static readonly CrmOpportunityStage[] OpenStages =
    [
        CrmOpportunityStage.Qualification, CrmOpportunityStage.NeedsAnalysis,
        CrmOpportunityStage.Proposal, CrmOpportunityStage.Negotiation
    ];

    public async Task<IActionResult> OnGetAsync(CrmOpportunityStage? stage = null, string? notice = null, string? error = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        StageFilter = stage.HasValue && Enum.IsDefined(stage.Value) ? stage : null;
        Notice = notice switch
        {
            "created" => "فرصت فروش ایجاد شد و در قیف فروش قرار گرفت.",
            "stage-updated" => "مرحله فرصت فروش به‌روزرسانی شد.",
            _ => null
        };
        Error = error switch
        {
            "invalid" => "اطلاعات فرصت معتبر نیست؛ عنوان، مشتری، مبلغ، ارز و احتمال موفقیت را بررسی کنید.",
            "notfound" => "مشتری یا فرصت در شرکت فعال پیدا نشد.",
            "transition" => "انتقال از وضعیت نهایی مجاز نیست.",
            "loss-reason" => "برای بستن فرصت به‌عنوان ناموفق، ثبت دلیل باخت الزامی است.",
            _ => null
        };

        Customers = await db.CrmCustomers.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CustomerOption(x.Id, x.Name, x.Organization)).ToListAsync();

        var all = db.CrmOpportunities.AsNoTracking();
        var counts = new Dictionary<CrmOpportunityStage, int>();
        foreach (var value in Enum.GetValues<CrmOpportunityStage>())
            counts[value] = await all.CountAsync(x => x.Stage == value);
        StageCounts = counts;
        OpenOpportunityCount = counts.Where(x => OpenStages.Contains(x.Key)).Sum(x => x.Value);

        var openValues = await all.Where(x => OpenStages.Contains(x.Stage) && x.Amount != null)
            .Select(x => new { x.Amount, x.ProbabilityPercent }).ToListAsync();
        WeightedPipelineValue = openValues.Sum(x => x.Amount!.Value * x.ProbabilityPercent / 100m);

        var query = from opportunity in all
                    join customer in db.CrmCustomers.AsNoTracking()
                        on new { opportunity.CompanyId, opportunity.CustomerId }
                        equals new { customer.CompanyId, CustomerId = customer.Id }
                    join user in db.Users.AsNoTracking()
                        on opportunity.OwnerUserId equals user.Id into users
                    from user in users.DefaultIfEmpty()
                    select new { Opportunity = opportunity, Customer = customer, Owner = user };
        if (StageFilter.HasValue)
            query = query.Where(x => x.Opportunity.Stage == StageFilter.Value);

        Opportunities = await query
            .OrderBy(x => x.Opportunity.Stage)
            .ThenBy(x => x.Opportunity.ExpectedCloseAtUtc == null)
            .ThenBy(x => x.Opportunity.ExpectedCloseAtUtc)
            .ThenByDescending(x => x.Opportunity.Id)
            .Take(300)
            .Select(x => new OpportunityRow(
                x.Opportunity.Id,
                x.Customer.Id,
                x.Opportunity.Title,
                x.Customer.Name,
                x.Customer.Organization,
                x.Opportunity.Amount,
                x.Opportunity.CurrencyCode,
                x.Opportunity.ProbabilityPercent,
                x.Opportunity.Stage,
                x.Opportunity.ExpectedCloseAtUtc,
                x.Owner == null
                    ? "کاربر نامشخص"
                    : (x.Owner.DisplayName != null && x.Owner.DisplayName != ""
                        ? x.Owner.DisplayName
                        : (x.Owner.UserName ?? "کاربر")),
                x.Opportunity.Source,
                x.Opportunity.Competitor))
            .ToListAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        Title = (Title ?? "").Trim();
        Description = (Description ?? "").Trim();
        CurrencyCode = (CurrencyCode ?? "").Trim().ToUpperInvariant();
        Source = (Source ?? "").Trim();
        Competitor = (Competitor ?? "").Trim();

        if (Title.Length is < 3 or > 160 || Description.Length > 4000 ||
            Source.Length > 100 || Competitor.Length > 160 ||
            (Amount.HasValue && (Amount.Value < 0 || Amount.Value > 9999999999999999.99m ||
                !Regex.IsMatch(CurrencyCode, "^[A-Z]{3}$"))) ||
            ProbabilityPercent is < 0 or > 100 || !OpenStages.Contains(InitialStage) ||
            (ExpectedCloseAt.HasValue && ExpectedCloseAt.Value.Date < DateTime.Today))
            return RedirectToPage(new { error = "invalid" });

        var customer = await db.CrmCustomers.FirstOrDefaultAsync(x => x.Id == CustomerId);
        if (customer is null) return RedirectToPage(new { error = "notfound" });
        var now = DateTime.UtcNow;
        await using var transaction = await db.Database.BeginTransactionAsync();
        var opportunity = new CrmOpportunity
        {
            CustomerId = customer.Id, Title = Title, Description = Description,
            Amount = Amount, CurrencyCode = Amount.HasValue ? CurrencyCode : null,
            ProbabilityPercent = ProbabilityPercent, Stage = InitialStage,
            ExpectedCloseAtUtc = ExpectedCloseAt?.ToUniversalTime(),
            OwnerUserId = UserId, Source = Source, Competitor = Competitor,
            CreatedAtUtc = now, UpdatedAtUtc = now
        };
        db.CrmOpportunities.Add(opportunity);
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = customer.Id, UserId = UserId, ActivityType = "فرصت فروش",
            Summary = $"ایجاد فرصت فروش: {Title}", OccurredAt = now
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.opportunity.created",
            Description = "فرصت فروش جدید ایجاد شد.", EntityType = "CrmOpportunity",
            EntityId = Title, OccurredAt = now
        });
        await db.SaveChangesAsync();
        db.CrmOpportunityStageEvents.Add(new CrmOpportunityStageEvent
        {
            OpportunityId = opportunity.Id, FromStage = null, ToStage = InitialStage,
            OccurredAtUtc = now, ChangedByUserId = UserId, AmountSnapshot = opportunity.Amount,
            CurrencyCodeSnapshot = opportunity.CurrencyCode, ProbabilityPercentSnapshot = opportunity.ProbabilityPercent,
            ExpectedCloseAtUtcSnapshot = opportunity.ExpectedCloseAtUtc, SourceSnapshot = opportunity.Source
        });
        await db.SaveChangesAsync();
        await transaction.CommitAsync();
        return RedirectToPage(new { notice = "created" });
    }

    public async Task<IActionResult> OnPostUpdateStageAsync(int id, CrmOpportunityStage stage, string? lossReason)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!Enum.IsDefined(stage)) return RedirectToPage(new { error = "invalid" });
        var opportunity = await db.CrmOpportunities.FirstOrDefaultAsync(x => x.Id == id);
        if (opportunity is null) return RedirectToPage(new { error = "notfound" });
        if (opportunity.OwnerUserId != UserId && !User.IsInRole("CompanyAdmin") && !User.IsInRole("SuperAdmin"))
            return Forbid();
        if (opportunity.Stage is CrmOpportunityStage.Won or CrmOpportunityStage.Lost)
            return RedirectToPage(new { error = "transition" });
        lossReason = (lossReason ?? "").Trim();
        if (stage == CrmOpportunityStage.Lost && lossReason.Length is < 3 or > 500)
            return RedirectToPage(new { error = "loss-reason" });

        var previousStage = opportunity.Stage;
        var transitionAtUtc = DateTime.UtcNow;
        opportunity.Stage = stage;
        opportunity.ProbabilityPercent = stage switch
        {
            CrmOpportunityStage.Won => 100,
            CrmOpportunityStage.Lost => 0,
            _ => opportunity.ProbabilityPercent
        };
        opportunity.LossReason = stage == CrmOpportunityStage.Lost ? lossReason : "";
        opportunity.UpdatedAtUtc = DateTime.UtcNow;
        db.CrmActivities.Add(new CrmActivity
        {
            CustomerId = opportunity.CustomerId, UserId = UserId, ActivityType = "تغییر مرحله فروش",
            Summary = $"فرصت «{opportunity.Title}» از {StageLabel(previousStage)} به {StageLabel(stage)} تغییر کرد.",
            OccurredAt = DateTime.UtcNow
        });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            UserId = UserId, ActionKey = "crm.opportunity.stage-changed",
            Description = $"مرحله فرصت فروش از {previousStage} به {stage} تغییر کرد.",
            EntityType = "CrmOpportunity", EntityId = id.ToString(), OccurredAt = DateTime.UtcNow
        });
        db.CrmOpportunityStageEvents.Add(new CrmOpportunityStageEvent
        {
            CompanyId = opportunity.CompanyId, OpportunityId = opportunity.Id,
            FromStage = previousStage, ToStage = stage, OccurredAtUtc = transitionAtUtc,
            ChangedByUserId = UserId, LossReason = stage == CrmOpportunityStage.Lost ? lossReason : "",
            AmountSnapshot = opportunity.Amount, CurrencyCodeSnapshot = opportunity.CurrencyCode,
            ProbabilityPercentSnapshot = opportunity.ProbabilityPercent,
            ExpectedCloseAtUtcSnapshot = opportunity.ExpectedCloseAtUtc, SourceSnapshot = opportunity.Source
        });
        await db.SaveChangesAsync();
        return RedirectToPage(new { notice = "stage-updated" });
    }

    public static string StageLabel(CrmOpportunityStage stage) => stage switch
    {
        CrmOpportunityStage.Qualification => "ارزیابی اولیه",
        CrmOpportunityStage.NeedsAnalysis => "نیازسنجی",
        CrmOpportunityStage.Proposal => "ارائه پیشنهاد",
        CrmOpportunityStage.Negotiation => "مذاکره",
        CrmOpportunityStage.Won => "موفق",
        CrmOpportunityStage.Lost => "ناموفق",
        _ => "نامشخص"
    };
}
