using System.Security.Claims;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Suggestions;

[Authorize]
public sealed class IndexModel(PortalDbContext db, MenuPermissionService permissions) : PageModel
{
    public sealed record EmployeeOption(string UserId, string DisplayName);
    public IReadOnlyList<EmployeeSuggestion> Items { get; private set; } = [];
    public string CurrentStage { get; private set; } = "dashboard";
    public IReadOnlyList<EmployeeOption> AvailableEmployees { get; private set; } = [];
    public bool CanReview { get; private set; }
    public bool CanApproveReward { get; private set; }
    public bool CanVerifyFinance { get; private set; }
    public bool CanManagePolicy { get; private set; }
    public int TotalCount { get; private set; }
    public int OverdueReviewCount { get; private set; }
    public int OverdueDecisionCount { get; private set; }
    public int ActiveEmployeeCount { get; private set; }
    public int ParticipantCount { get; private set; }
    public decimal ParticipationRate { get; private set; }
    public decimal VerifiedNetBenefitTotal { get; private set; }
    public int PendingEffectivenessCount { get; private set; }
    public int OverdueEffectivenessCount { get; private set; }
    public int PolicyMinimumCommitteeVotes { get; private set; } = 2;
    public int PolicyReviewSlaDays { get; private set; } = 3;
    public int PolicyDecisionSlaDays { get; private set; } = 7;
    public bool PolicyRequirePilotForUrgent { get; private set; } = true;
    public string? PolicyRewardDescription { get; private set; }
    public int SubmittedCount { get; private set; }
    public int InProgressCount { get; private set; }
    public int ImplementedCount { get; private set; }
    public int FilteredCount { get; private set; }
    public int TotalPages { get; private set; } = 1;
    public const int PageSize = 20;
    [BindProperty(SupportsGet = true)] public string? SearchTerm { get; set; }
    [BindProperty(SupportsGet = true)] public string? StatusFilter { get; set; }
    [BindProperty(SupportsGet = true)] public int PageNumber { get; set; } = 1;

    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string ProblemStatement { get; set; } = "";
    [BindProperty] public string ProposedSolution { get; set; } = "";
    [BindProperty] public string? ExpectedBenefit { get; set; }
    [BindProperty] public string? Department { get; set; }
    [BindProperty] public string? AffectedArea { get; set; }
    [BindProperty] public SuggestionCategory Category { get; set; }
    [BindProperty] public bool IsUrgent { get; set; }
    [BindProperty] public bool IsAnonymousToReviewers { get; set; }
    [BindProperty] public List<string> ContributorUserIds { get; set; } = [];

    [BindProperty] public int TechnicalScore { get; set; }
    [BindProperty] public int EconomicScore { get; set; }
    [BindProperty] public int SafetyQualityScore { get; set; }
    [BindProperty] public string? ReviewNotes { get; set; }
    [BindProperty] public string ReviewRecommendation { get; set; } = "pilot";
    [BindProperty] public string Decision { get; set; } = "";
    [BindProperty] public string? DecisionReason { get; set; }

    [BindProperty] public string? PilotBaseline { get; set; }
    [BindProperty] public string? PilotTarget { get; set; }
    [BindProperty] public string? PilotStartPersian { get; set; }
    [BindProperty] public string? PilotEndPersian { get; set; }
    [BindProperty] public string? ImplementationOwnerUserId { get; set; }

    [BindProperty] public decimal GrossBenefit { get; set; }
    [BindProperty] public decimal ImplementationCost { get; set; }
    [BindProperty] public string? BenefitEvidenceReference { get; set; }
    [BindProperty] public string? FinanceVerificationNote { get; set; }
    [BindProperty] public decimal ProposedRewardAmount { get; set; }
    [BindProperty] public decimal ApprovedRewardAmount { get; set; }
    [BindProperty] public string? RewardPaymentReference { get; set; }
    [BindProperty] public string? RolloutReference { get; set; }
    [BindProperty] public string? SopReference { get; set; }
    [BindProperty] public string? TrainingEvidenceReference { get; set; }
    [BindProperty] public decimal EffectivenessNetBenefit { get; set; }
    [BindProperty] public string? EffectivenessOutcomeSummary { get; set; }
    [BindProperty] public string? EffectivenessEvidenceReference { get; set; }
    [BindProperty] public bool EffectivenessIsEffective { get; set; }
    [BindProperty] public int MinimumCommitteeVotes { get; set; } = 2;
    [BindProperty] public int ReviewSlaDays { get; set; } = 3;
    [BindProperty] public int DecisionSlaDays { get; set; } = 7;
    [BindProperty] public bool RequirePilotForUrgent { get; set; } = true;
    [BindProperty] public string? RewardPolicyDescription { get; set; }


    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is null || !await permissions.CanAccessAsync(User, "Suggestions", ct)) return Forbid();

        CurrentStage = ResolveStage(Request.Path.Value);
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        var canReview = role is "SuperAdmin" or "CompanyAdmin" or "HRManager";
        var canFinance = role is "SuperAdmin" or "CompanyAdmin" or "HRManager" or "FinanceManager";

        if ((CurrentStage is "committee" or "pilots" or "implementation") && !canReview) return Forbid();
        if (CurrentStage == "finance" && !canFinance) return Forbid();
        if (CurrentStage == "reports" && !canFinance) return Forbid();
        if (CurrentStage == "settings" && role is not ("SuperAdmin" or "CompanyAdmin")) return Forbid();

        await LoadAsync(ct);
        return Page();
    }

    private static string ResolveStage(string? path)
    {
        var normalized = (path ?? string.Empty).TrimEnd('/').ToLowerInvariant();
        return normalized switch
        {
            "/suggestions/submit" => "submit",
            "/suggestions/my" => "my",
            "/suggestions/settings" => "settings",
            "/suggestions/committee" => "committee",
            "/suggestions/pilots" => "pilots",
            "/suggestions/finance" => "finance",
            "/suggestions/implementation" => "implementation",
            "/suggestions/reports" => "reports",
            _ => "dashboard"
        };
    }

    public async Task<IActionResult> OnPostSavePolicyAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is null || !await permissions.CanAccessAsync(User, "Suggestions", ct)) return Forbid();
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        if (role is not ("SuperAdmin" or "CompanyAdmin")) return Forbid();
        if (MinimumCommitteeVotes is < 1 or > 5 || ReviewSlaDays is < 1 or > 90
            || DecisionSlaDays is < 1 or > 90 || (RewardPolicyDescription?.Length ?? 0) > 2000)
            return BadRequest("نصاب کمیته باید ۱ تا ۵ و مهلت‌ها باید ۱ تا ۹۰ روز باشند.");
        var companyId = db.CurrentCompanyId.Value;
        var policy = await db.CompanySuggestionPolicies.SingleOrDefaultAsync(ct);
        if (policy is null)
        {
            policy = new CompanySuggestionPolicy { CompanyId = companyId };
            db.CompanySuggestionPolicies.Add(policy);
        }
        policy.MinimumCommitteeVotes = MinimumCommitteeVotes;
        policy.ReviewSlaDays = ReviewSlaDays;
        policy.DecisionSlaDays = DecisionSlaDays;
        policy.RequirePilotForUrgent = RequirePilotForUrgent;
        policy.RewardPolicyDescription = RewardPolicyDescription?.Trim();
        policy.UpdatedByUserId = UserId;
        policy.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "سیاست و مهلت‌های نظام پیشنهادات ذخیره شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is null || !await permissions.CanAccessAsync(User, "Suggestions", ct)) return Forbid();
        Title = (Title ?? "").Trim();
        ProblemStatement = (ProblemStatement ?? "").Trim();
        ProposedSolution = (ProposedSolution ?? "").Trim();
        if (Title.Length is < 5 or > 200) ModelState.AddModelError(nameof(Title), "عنوان باید بین ۵ تا ۲۰۰ نویسه باشد.");
        if (ProblemStatement.Length < 20) ModelState.AddModelError(nameof(ProblemStatement), "شرح وضعیت موجود را دقیق‌تر وارد کنید.");
        if (ProposedSolution.Length < 20) ModelState.AddModelError(nameof(ProposedSolution), "راهکار پیشنهادی باید حداقل ۲۰ نویسه باشد.");
        if (!Enum.IsDefined(Category)) ModelState.AddModelError(nameof(Category), "دسته‌بندی معتبر نیست.");
        if (!ModelState.IsValid) { await LoadAsync(ct); return Page(); }

        var companyId = db.CurrentCompanyId!.Value;
        var coAuthors = (ContributorUserIds ?? []).Where(x => !string.IsNullOrWhiteSpace(x) && x != UserId)
            .Distinct(StringComparer.Ordinal).ToArray();
        if (coAuthors.Length > 10)
        {
            ModelState.AddModelError(nameof(ContributorUserIds), "حداکثر ۱۰ همکار برای هر پیشنهاد قابل ثبت است.");
            await LoadAsync(ct);
            return Page();
        }
        var validCoAuthors = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && coAuthors.Contains(x.UserId))
            .Select(x => x.UserId).ToListAsync(ct);
        if (validCoAuthors.Count != coAuthors.Length)
        {
            ModelState.AddModelError(nameof(ContributorUserIds), "یک یا چند همکار انتخاب‌شده عضو فعال شرکت جاری نیستند.");
            await LoadAsync(ct);
            return Page();
        }

        var now = DateTime.UtcNow;
        var policy = await db.CompanySuggestionPolicies.SingleOrDefaultAsync(ct) ?? new CompanySuggestionPolicy { CompanyId = companyId };
        var suggestion = new EmployeeSuggestion
        {
            CompanyId = companyId,
            TrackingCode = $"SP-{now:yyyyMMdd}-{Guid.NewGuid():N}"[..28].ToUpperInvariant(),
            Title = Title, ProblemStatement = ProblemStatement, ProposedSolution = ProposedSolution,
            ExpectedBenefit = ExpectedBenefit?.Trim(), Department = Department?.Trim(),
            AffectedArea = AffectedArea?.Trim(), Category = Category, IsUrgent = IsUrgent, IsAnonymousToReviewers = IsAnonymousToReviewers,
            SubmittedByUserId = UserId, LastUpdatedByUserId = UserId,
            Status = SuggestionStatus.Submitted, ReviewDueAtUtc = now.AddDays(policy.ReviewSlaDays), SubmittedAtUtc = now, UpdatedAtUtc = now
        };
        suggestion.Contributors.Add(new SuggestionContributor { CompanyId = companyId, UserId = UserId, IsPrimarySubmitter = true, AddedAtUtc = now });
        foreach (var contributorId in coAuthors)
            suggestion.Contributors.Add(new SuggestionContributor { CompanyId = companyId, UserId = contributorId, IsPrimarySubmitter = false, AddedAtUtc = now });
        suggestion.Events.Add(new SuggestionEvent { CompanyId = companyId, ActorUserId = UserId, EventType = "Submitted", Details = "پیشنهاد توسط کارمند ثبت شد.", OccurredAtUtc = now });
        db.Add(suggestion);
        var reviewers = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && (x.Role == "CompanyAdmin" || x.Role == "HRManager"))
            .Select(x => x.UserId).Distinct().ToListAsync(ct);
        foreach (var reviewerId in reviewers)
            db.Notifications.Add(new PortalNotification
            {
                CompanyId = companyId, UserId = reviewerId, Title = "پیشنهاد جدید",
                Message = "پیشنهاد «" + suggestion.Title + "» با کد " + suggestion.TrackingCode + " ثبت شد.",
                Link = "/Suggestions/Committee", CreatedAt = now
            });
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "پیشنهاد با کد پیگیری " + suggestion.TrackingCode + " ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnGetExportCsvAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is null || !await permissions.CanAccessAsync(User, "Suggestions", ct)) return Forbid();
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        if (role is not ("SuperAdmin" or "CompanyAdmin" or "HRManager" or "FinanceManager")) return Forbid();
        var items = await db.EmployeeSuggestions.Include(x => x.Contributors).AsNoTracking()
            .OrderByDescending(x => x.SubmittedAtUtc).ToListAsync(ct);
        static string Csv(string? value) => "\"" + (value ?? "").Replace("\"", "\"\"") + "\"";
        static string PersianDate(DateTime? value)
        {
            if (value is null) return "";
            var local = value.Value.ToLocalTime();
            var calendar = new PersianCalendar();
            return $"{calendar.GetYear(local):0000}/{calendar.GetMonth(local):00}/{calendar.GetDayOfMonth(local):00} {local:HH:mm}";
        }
        static string StatusText(SuggestionStatus status) => status switch
        {
            SuggestionStatus.Submitted => "ثبت‌شده",
            SuggestionStatus.UnderReview => "در حال ارزیابی",
            SuggestionStatus.NeedsRevision => "نیازمند اصلاح",
            SuggestionStatus.Approved => "تصویب‌شده",
            SuggestionStatus.Pilot => "اجرای آزمایشی",
            SuggestionStatus.BenefitVerification => "در انتظار تأیید مالی",
            SuggestionStatus.BenefitVerified => "منافع تأییدشده",
            SuggestionStatus.RewardPending => "در انتظار تسویه پاداش",
            SuggestionStatus.Implemented => "اجراشده",
            SuggestionStatus.Rejected => "ردشده",
            SuggestionStatus.Duplicate => "تکراری",
            SuggestionStatus.Closed => "بسته‌شده",
            _ => "نامشخص"
        };
        var builder = new System.Text.StringBuilder();
        builder.AppendLine("کد پیگیری,عنوان,حوزه,وضعیت,تاریخ ثبت شمسی,سررسید بررسی شمسی,سررسید تصمیم شمسی,منفعت ناخالص تأییدشده,هزینه اجرا,منفعت خالص تأییدشده,پاداش مصوب,تعداد همکاران");
        foreach (var item in items)
        {
            builder.AppendLine(string.Join(",", new[]
            {
                Csv(item.TrackingCode), Csv(item.Title), Csv(item.Category.ToPersian()), Csv(StatusText(item.Status)),
                Csv(PersianDate(item.SubmittedAtUtc)), Csv(PersianDate(item.ReviewDueAtUtc)),
                Csv(PersianDate(item.DecisionDueAtUtc)), Csv(item.VerifiedGrossBenefit?.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(item.ImplementationCost?.ToString("0.00", CultureInfo.InvariantCulture)), Csv(item.VerifiedNetBenefit?.ToString("0.00", CultureInfo.InvariantCulture)),
                Csv(item.ApprovedRewardAmount?.ToString("0.00", CultureInfo.InvariantCulture)), Csv(item.Contributors.Count.ToString(CultureInfo.InvariantCulture))
            }));
        }
        var bytes = System.Text.Encoding.UTF8.GetPreamble()
            .Concat(System.Text.Encoding.UTF8.GetBytes(builder.ToString())).ToArray();
        return File(bytes, "text/csv; charset=utf-8", "employee-suggestions.csv");
    }

    public async Task<IActionResult> OnPostResubmitAsync(int id, CancellationToken ct)
    {
        if (db.CurrentCompanyId is null || !await permissions.CanAccessAsync(User, "Suggestions", ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (item.SubmittedByUserId != UserId || item.Status != SuggestionStatus.NeedsRevision) return Forbid();
        var resubmitAt = DateTime.UtcNow;
        var resubmitPolicy = await db.CompanySuggestionPolicies.SingleOrDefaultAsync(ct);
        item.ReviewDueAtUtc = resubmitAt.AddDays(resubmitPolicy?.ReviewSlaDays ?? 3);
        item.DecisionDueAtUtc = null;
        item.FirstReviewedAtUtc = null;
        item.DecisionAtUtc = null;
        SuggestionWorkflow.Transition(item, SuggestionStatus.Submitted, UserId, "پیشنهاد پس از اصلاح مجدداً ارسال شد.", resubmitAt);
        var reviewers = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == item.CompanyId && x.IsActive && (x.Role == "CompanyAdmin" || x.Role == "HRManager"))
            .Select(x => x.UserId).Distinct().ToListAsync(ct);
        foreach (var reviewerId in reviewers)
            db.Notifications.Add(new PortalNotification
            {
                CompanyId = item.CompanyId, UserId = reviewerId, Title = "پیشنهاد اصلاح‌شده",
                Message = $"پیشنهاد «{item.Title}» مجدداً ارسال شد.", Link = "/Suggestions/My", CreatedAt = DateTime.UtcNow
            });
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "پیشنهاد اصلاح‌شده مجدداً ارسال شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReviewAsync(int id, CancellationToken ct)
    {
        if (!await EnsureReviewerAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(item, UserId)) return Forbid();
        var eligibleReviewerIds = await GetEligibleReviewerIdsAsync(item.CompanyId, item, ct);
        if (!eligibleReviewerIds.Contains(UserId, StringComparer.Ordinal)) return Forbid();
        if (item.Status is not (SuggestionStatus.Submitted or SuggestionStatus.UnderReview)) return BadRequest();
        if (TechnicalScore is < 0 or > 100 || EconomicScore is < 0 or > 100 || SafetyQualityScore is < 0 or > 100
            || (ReviewNotes?.Length ?? 0) > 900) return BadRequest("امتیازها باید بین ۰ تا ۱۰۰ و یادداشت حداکثر ۱۰۰۰ نویسه باشد.");
        var recommendation = ReviewRecommendation.Trim().ToLowerInvariant() switch
        {
            "approve" => SuggestionRecommendation.Approve,
            "pilot" => SuggestionRecommendation.Pilot,
            "revise" => SuggestionRecommendation.Revise,
            "reject" => SuggestionRecommendation.Reject,
            "duplicate" => SuggestionRecommendation.Duplicate,
            _ => (SuggestionRecommendation?)null
        };
        if (recommendation is null) return BadRequest("نظر کمیته معتبر نیست.");
        var now = DateTime.UtcNow;
        if (item.Status == SuggestionStatus.Submitted)
        {
            SuggestionWorkflow.Transition(item, SuggestionStatus.UnderReview, UserId, "ورود به مرحله ارزیابی کمیته", now);
            item.FirstReviewedAtUtc = now;
            var policy = await db.CompanySuggestionPolicies.SingleOrDefaultAsync(ct);
            item.DecisionDueAtUtc = now.AddDays(policy?.DecisionSlaDays ?? 7);
        }

        var vote = await db.SuggestionReviewVotes.SingleOrDefaultAsync(x => x.SuggestionId == id && x.ReviewerUserId == UserId, ct);
        if (vote is null)
        {
            vote = new SuggestionReviewVote { CompanyId = db.CurrentCompanyId!.Value, SuggestionId = id, ReviewerUserId = UserId };
            db.SuggestionReviewVotes.Add(vote);
        }
        vote.TechnicalScore = TechnicalScore;
        vote.EconomicScore = EconomicScore;
        vote.SafetyQualityScore = SafetyQualityScore;
        vote.Recommendation = recommendation.Value;
        vote.Comment = ReviewNotes?.Trim();
        vote.VotedAtUtc = now;
        item.AssignedReviewerUserId = UserId;
        item.LastUpdatedByUserId = UserId;
        item.UpdatedAtUtc = now;
        item.Events.Add(new SuggestionEvent { CompanyId = item.CompanyId, ActorUserId = UserId, EventType = "CommitteeVoteRecorded", Details = $"نظر کمیته: {recommendation.Value}؛ {ReviewNotes}", OccurredAtUtc = now });
        await db.SaveChangesAsync(ct);

        var votes = await db.SuggestionReviewVotes.Where(x => x.SuggestionId == id && eligibleReviewerIds.Contains(x.ReviewerUserId)).ToListAsync(ct);
        item.TechnicalScore = (int)Math.Round(votes.Average(x => x.TechnicalScore));
        item.EconomicScore = (int)Math.Round(votes.Average(x => x.EconomicScore));
        item.SafetyQualityScore = (int)Math.Round(votes.Average(x => x.SafetyQualityScore));
        item.ReviewNotes = $"تعداد رأی: {votes.Count}؛ آخرین نظر: {recommendation.Value}";
        await db.SaveChangesAsync(ct);
        TempData["Success"] = $"رأی شما ثبت شد. تعداد آرای معتبر: {votes.Count}.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDecisionAsync(int id, CancellationToken ct)
    {
        if (!await EnsureReviewerAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(item, UserId)) return Forbid();
        if (item.Status != SuggestionStatus.UnderReview) return BadRequest();
        var companyId = db.CurrentCompanyId!.Value;
        var activeReviewerIds = await GetEligibleReviewerIdsAsync(item.CompanyId, item, ct);
        var votes = await db.SuggestionReviewVotes
            .Where(x => x.SuggestionId == id && activeReviewerIds.Contains(x.ReviewerUserId)).ToListAsync(ct);
        var policy = await db.CompanySuggestionPolicies.SingleOrDefaultAsync(ct);
        var quorum = policy?.MinimumCommitteeVotes ?? 2;
        if (activeReviewerIds.Count < quorum || votes.Select(x => x.ReviewerUserId).Distinct(StringComparer.Ordinal).Count() < quorum)
        {
            TempData["Success"] = $"برای تصمیم نهایی حداقل {quorum} رأی از اعضای فعال کمیته لازم است.";
            return RedirectToPage();
        }
        var next = Decision.Trim().ToLowerInvariant() switch
        {
            "approve" => SuggestionStatus.Approved,
            "pilot" => SuggestionStatus.Pilot,
            "revise" => SuggestionStatus.NeedsRevision,
            "reject" => SuggestionStatus.Rejected,
            "duplicate" => SuggestionStatus.Duplicate,
            _ => (SuggestionStatus?)null
        };
        if (next is null || string.IsNullOrWhiteSpace(DecisionReason) || DecisionReason.Length > 900) return BadRequest("تصمیم و دلیل آن الزامی است؛ دلیل حداکثر ۹۰۰ نویسه باشد.");
        if (item.IsUrgent && (policy?.RequirePilotForUrgent ?? true) && next == SuggestionStatus.Approved)
            return BadRequest("پیشنهاد فوری طبق سیاست شرکت باید با رأی اجرای آزمایشی تصویب شود.");
        var requiredRecommendation = next.Value switch
        {
            SuggestionStatus.Approved => SuggestionRecommendation.Approve,
            SuggestionStatus.Pilot => SuggestionRecommendation.Pilot,
            SuggestionStatus.NeedsRevision => SuggestionRecommendation.Revise,
            SuggestionStatus.Rejected => SuggestionRecommendation.Reject,
            SuggestionStatus.Duplicate => SuggestionRecommendation.Duplicate,
            _ => (SuggestionRecommendation?)null
        };
        var matchingVotes = requiredRecommendation is null ? 0 : votes.Count(x => x.Recommendation == requiredRecommendation.Value);
        if (matchingVotes < (votes.Count / 2 + 1))
        {
            TempData["Success"] = "تصمیم انتخاب‌شده اکثریت آرای کمیته را ندارد؛ رأی‌گیری یا بررسی مجدد لازم است.";
            return RedirectToPage();
        }
        item.DecisionReason = DecisionReason.Trim();
        item.DecisionAtUtc = DateTime.UtcNow;
        SuggestionWorkflow.Transition(item, next.Value, UserId, item.DecisionReason, DateTime.UtcNow);
        AddContributorNotifications(item, "نتیجه بررسی پیشنهاد", $"وضعیت پیشنهاد «{item.Title}» تغییر کرد: {item.Status}.");
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "تصمیم کمیته ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostPilotAsync(int id, CancellationToken ct)
    {
        if (!await EnsureReviewerAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(item, UserId)) return Forbid();
        if (item.Status != SuggestionStatus.Approved && item.Status != SuggestionStatus.Pilot) return BadRequest();
        if (!PersianDateParser.TryParseDate(PilotStartPersian, out var pilotStartDate)
            || !PersianDateParser.TryParseDate(PilotEndPersian, out var pilotEndDate)
            || pilotEndDate <= pilotStartDate
            || string.IsNullOrWhiteSpace(PilotBaseline) || string.IsNullOrWhiteSpace(PilotTarget))
            return BadRequest("تاریخ شروع و پایان را به شمسی و با قالب ۱۴۰۵/۰۹/۲۰ وارد کنید؛ پایان باید بعد از شروع باشد.");
        if (!string.IsNullOrWhiteSpace(ImplementationOwnerUserId))
        {
            var ownerIsMember = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(x => x.CompanyId == db.CurrentCompanyId && x.UserId == ImplementationOwnerUserId && x.IsActive, ct);
            if (!ownerIsMember) return BadRequest("مسئول اجرا باید عضو فعال شرکت جاری باشد.");
        }
        item.PilotStartUtc = DateTime.SpecifyKind(pilotStartDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        item.PilotEndUtc = DateTime.SpecifyKind(pilotEndDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        item.PilotBaseline = PilotBaseline.Trim();
        item.PilotTarget = PilotTarget.Trim();
        item.ImplementationOwnerUserId = ImplementationOwnerUserId?.Trim();
        if (item.Status == SuggestionStatus.Approved)
            SuggestionWorkflow.Transition(item, SuggestionStatus.Pilot, UserId, "برنامه پایلوت ثبت شد.", DateTime.UtcNow);
        else
        {
            item.LastUpdatedByUserId = UserId;
            item.UpdatedAtUtc = DateTime.UtcNow;
            item.Events.Add(new SuggestionEvent { CompanyId = item.CompanyId, ActorUserId = UserId, EventType = "PilotPlanUpdated", Details = "برنامه پایلوت به‌روزرسانی شد.", OccurredAtUtc = DateTime.UtcNow });
        }
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "برنامه اجرای آزمایشی ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSubmitBenefitAsync(int id, CancellationToken ct)
    {
        if (!await EnsureReviewerAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(item, UserId)) return Forbid();
        if (item.Status != SuggestionStatus.Pilot || GrossBenefit < 0 || ImplementationCost < 0
            || string.IsNullOrWhiteSpace(BenefitEvidenceReference)) return BadRequest();
        item.VerifiedGrossBenefit = GrossBenefit;
        item.ImplementationCost = ImplementationCost;
        item.VerifiedNetBenefit = SuggestionWorkflow.CalculateNetBenefit(GrossBenefit, ImplementationCost);
        item.BenefitEvidenceReference = BenefitEvidenceReference.Trim();
        SuggestionWorkflow.Transition(item, SuggestionStatus.BenefitVerification, UserId,
            "نتیجه عملیاتی پایلوت ثبت شد و برای راستی‌آزمایی مالی ارسال شد.", DateTime.UtcNow);
        await NotifyRolesAsync(item.CompanyId, ["FinanceManager", "CompanyAdmin"], "درخواست راستی‌آزمایی مالی", $"منافع پیشنهاد «{item.Title}» برای بررسی مالی ارسال شد.", ct);
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "نتیجه پایلوت ثبت شد و در انتظار تأیید مستقل مالی است.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostVerifyBenefitAsync(int id, CancellationToken ct)
    {
        if (!await EnsureFinanceVerifierAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(item, UserId)) return Forbid();
        if (item.Status != SuggestionStatus.BenefitVerification || item.VerifiedNetBenefit is null
            || string.IsNullOrWhiteSpace(item.BenefitEvidenceReference)) return BadRequest();
        var now = DateTime.UtcNow;
        item.BenefitVerifiedByUserId = UserId;
        item.BenefitVerifiedAtUtc = now;
        if ((FinanceVerificationNote?.Length ?? 0) > 900) return BadRequest("یادداشت مالی حداکثر ۹۰۰ نویسه باشد.");
        item.FinanceVerificationNote = FinanceVerificationNote?.Trim();
        SuggestionWorkflow.Transition(item, SuggestionStatus.BenefitVerified, UserId,
            "منافع مالی با مستندات بررسی و تأیید شد: " + (item.FinanceVerificationNote ?? "بدون توضیح"), now);
        AddContributorNotifications(item, "تأیید منافع مالی", $"منافع مالی پیشنهاد «{item.Title}» تأیید شد و برای تصویب پاداش ارسال گردید.");
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "راستی‌آزمایی مستقل مالی منافع ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRewardAsync(int id, CancellationToken ct)
    {
        if (!await EnsureRewardApproverAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.CanApproveReward(item, UserId, ProposedRewardAmount, ApprovedRewardAmount)) return BadRequest();

        item.ProposedRewardAmount = ProposedRewardAmount;
        item.ApprovedRewardAmount = ApprovedRewardAmount;
        item.RewardApprovedByUserId = UserId;
        item.RewardApprovedAtUtc = DateTime.UtcNow;
        SuggestionWorkflow.Transition(item, SuggestionStatus.RewardPending, UserId, "پاداش توسط نقش مجاز تصویب شد؛ پرداخت باید در سامانه مالی/حقوق انجام شود.", DateTime.UtcNow);
        await NotifyRolesAsync(item.CompanyId, ["FinanceManager", "CompanyAdmin"], "پاداش در انتظار تسویه", $"پاداش پیشنهاد «{item.Title}» تصویب شد و نیازمند ثبت تسویه است.", ct);
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "تصویب پاداش ثبت شد؛ این سامانه پرداخت حقوق انجام نمی‌دهد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRecordEffectivenessReviewAsync(int reviewId, CancellationToken ct)
    {
        if (!await EnsureReviewerAsync(ct)) return Forbid();
        var review = await db.SuggestionEffectivenessReviews.SingleOrDefaultAsync(x => x.Id == reviewId, ct);
        if (review is null) return NotFound();
        if (review.Status != SuggestionEffectivenessStatus.Pending || EffectivenessNetBenefit < 0
            || string.IsNullOrWhiteSpace(EffectivenessOutcomeSummary) || EffectivenessOutcomeSummary.Length < 20
            || EffectivenessOutcomeSummary.Length > 2000 || string.IsNullOrWhiteSpace(EffectivenessEvidenceReference)
            || EffectivenessEvidenceReference.Length > 500) return BadRequest("نتیجه، مستند و منفعت غیرمنفی الزامی است.");
        var suggestion = await db.EmployeeSuggestions.Include(x => x.Events).Include(x => x.Contributors)
            .SingleOrDefaultAsync(x => x.Id == review.SuggestionId, ct);
        if (suggestion is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(suggestion, UserId)) return Forbid();
        var now = DateTime.UtcNow;
        review.VerifiedNetBenefit = EffectivenessNetBenefit;
        review.OutcomeSummary = EffectivenessOutcomeSummary.Trim();
        review.EvidenceReference = EffectivenessEvidenceReference.Trim();
        review.ReviewerUserId = UserId;
        review.ReviewedAtUtc = now;
        review.IsEffective = EffectivenessIsEffective;
        review.Status = EffectivenessIsEffective
            ? SuggestionEffectivenessStatus.VerifiedEffective
            : SuggestionEffectivenessStatus.NotEffective;
        suggestion.Events.Add(new SuggestionEvent
        {
            CompanyId = suggestion.CompanyId, ActorUserId = UserId,
            EventType = "EffectivenessReview:" + review.ReviewPeriodMonths,
            Details = (EffectivenessIsEffective ? "اثربخشی تأیید شد: " : "اثربخشی تأیید نشد: ") + review.OutcomeSummary,
            OccurredAtUtc = now
        });
        AddContributorNotifications(suggestion, "نتیجه بازبینی اثربخشی",
            $"نتیجه بازبینی {review.ReviewPeriodMonths} ماهه پیشنهاد «{suggestion.Title}» ثبت شد.");
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "بازبینی اثربخشی ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostConfirmRewardPaymentAsync(int id, CancellationToken ct)
    {
        if (!await EnsureFinanceVerifierAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.CanConfirmRewardPayment(item, UserId)) return Forbid();
        if (item.Status != SuggestionStatus.RewardPending || string.IsNullOrWhiteSpace(RewardPaymentReference))
            return BadRequest("ارجاع پرداخت یا تحویل پاداش الزامی است.");
        var now = DateTime.UtcNow;
        item.RewardPaidByUserId = UserId;
        item.RewardPaidAtUtc = now;
        item.RewardPaymentReference = RewardPaymentReference.Trim();
        SuggestionWorkflow.Transition(item, SuggestionStatus.Implemented, UserId,
            "پرداخت/تحویل پاداش با ارجاع " + item.RewardPaymentReference + " تأیید شد.", now);
        AddContributorNotifications(item, "تسویه پاداش", $"تسویه پاداش پیشنهاد «{item.Title}» ثبت شد.");
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "تسویه پاداش ثبت شد و پیشنهاد به مرحله اجراشده رسید.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCloseAsync(int id, CancellationToken ct)
    {
        if (!await EnsureReviewerAsync(ct)) return Forbid();
        var item = await db.Set<EmployeeSuggestion>().Include(x => x.Events).Include(x => x.Contributors).SingleOrDefaultAsync(x => x.Id == id, ct);
        if (item is null) return NotFound();
        if (!SuggestionWorkflow.IsEligibleForIndependentReview(item, UserId)) return Forbid();
        if (item.Status != SuggestionStatus.Implemented || string.IsNullOrWhiteSpace(RolloutReference)
            || string.IsNullOrWhiteSpace(SopReference) || RolloutReference.Length > 500 || SopReference.Length > 300
            || (TrainingEvidenceReference?.Length ?? 0) > 300) return BadRequest("مرجع استقرار و شماره/مرجع دستورالعمل استاندارد الزامی است.");
        item.RolloutReference = RolloutReference.Trim();
        item.SopReference = SopReference.Trim();
        item.TrainingEvidenceReference = TrainingEvidenceReference?.Trim();
        var closedAt = DateTime.UtcNow;
        item.EffectivenessReviewDueAtUtc = closedAt.AddMonths(3);
        SuggestionWorkflow.Transition(item, SuggestionStatus.Closed, UserId, "چرخه پس از استقرار، ثبت دستورالعمل و برنامه بازبینی اثربخشی بسته شد.", closedAt);
        foreach (var period in new[] { 3, 6, 12 })
        {
            var exists = await db.SuggestionEffectivenessReviews.AnyAsync(x => x.SuggestionId == id && x.ReviewPeriodMonths == period, ct);
            if (!exists)
                db.SuggestionEffectivenessReviews.Add(new SuggestionEffectivenessReview
                {
                    CompanyId = item.CompanyId, SuggestionId = id, ReviewPeriodMonths = period,
                    DueAtUtc = closedAt.AddMonths(period), Status = SuggestionEffectivenessStatus.Pending
                });
        }
        item.Events.Add(new SuggestionEvent { CompanyId = item.CompanyId, ActorUserId = UserId,
            EventType = "EffectivenessScheduleCreated", Details = "بازبینی‌های اثربخشی ۳، ۶ و ۱۲ ماهه زمان‌بندی شد.", OccurredAtUtc = closedAt });
        await db.SaveChangesAsync(ct);
        TempData["Success"] = "چرخه پیشنهاد به‌روزرسانی شد.";
        return RedirectToPage();
    }

    private async Task NotifyRolesAsync(int companyId, string[] roles, string title, string message, CancellationToken ct)
    {
        var recipients = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && roles.Contains(x.Role))
            .Select(x => x.UserId).Distinct().ToListAsync(ct);
        foreach (var recipient in recipients)
            db.Notifications.Add(new PortalNotification
            {
                CompanyId = companyId, UserId = recipient, Title = title,
                Message = message, Link = "/Suggestions/Finance", CreatedAt = DateTime.UtcNow
            });
    }

    private void AddContributorNotifications(EmployeeSuggestion item, string title, string message)
    {
        foreach (var contributorId in item.Contributors.Select(x => x.UserId).Distinct(StringComparer.Ordinal))
            db.Notifications.Add(new PortalNotification
            {
                CompanyId = item.CompanyId, UserId = contributorId, Title = title,
                Message = message, Link = "/Suggestions/My", CreatedAt = DateTime.UtcNow
            });
    }

    private async Task<List<string>> GetEligibleReviewerIdsAsync(int companyId, EmployeeSuggestion item, CancellationToken ct)
    {
        var excludedIds = item.Contributors.Select(x => x.UserId)
            .Append(item.SubmittedByUserId)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive
                && (x.Role == "CompanyAdmin" || x.Role == "HRManager")
                && !excludedIds.Contains(x.UserId))
            .Select(x => x.UserId)
            .Distinct()
            .ToListAsync(ct);
    }

    private async Task<bool> EnsureReviewerAsync(CancellationToken ct)
    {
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        CanReview = role is "SuperAdmin" or "CompanyAdmin" or "HRManager";
        return CanReview && await permissions.CanAccessAsync(User, "Suggestions", ct);
    }

    private async Task<bool> EnsureRewardApproverAsync(CancellationToken ct)
    {
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        CanApproveReward = role is "SuperAdmin" or "CompanyAdmin" or "HRManager";
        return CanApproveReward && await permissions.CanAccessAsync(User, "Suggestions", ct);
    }

    private async Task<bool> EnsureFinanceVerifierAsync(CancellationToken ct)
    {
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        CanVerifyFinance = role is "SuperAdmin" or "CompanyAdmin" or "FinanceManager";
        return CanVerifyFinance && await permissions.CanAccessAsync(User, "Suggestions", ct);
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        CurrentStage = ResolveStage(Request.Path.Value);
        var role = await permissions.GetCurrentRoleAsync(User, ct);
        CanReview = role is "SuperAdmin" or "CompanyAdmin" or "HRManager";
        CanApproveReward = role is "SuperAdmin" or "CompanyAdmin" or "HRManager";
        CanVerifyFinance = role is "SuperAdmin" or "CompanyAdmin" or "FinanceManager";
        CanManagePolicy = role is "SuperAdmin" or "CompanyAdmin";
        var policy = await db.CompanySuggestionPolicies.AsNoTracking().SingleOrDefaultAsync(ct);
        PolicyMinimumCommitteeVotes = policy?.MinimumCommitteeVotes ?? 2;
        PolicyReviewSlaDays = policy?.ReviewSlaDays ?? 3;
        PolicyDecisionSlaDays = policy?.DecisionSlaDays ?? 7;
        PolicyRequirePilotForUrgent = policy?.RequirePilotForUrgent ?? true;
        PolicyRewardDescription = policy?.RewardPolicyDescription;
        MinimumCommitteeVotes = PolicyMinimumCommitteeVotes;
        ReviewSlaDays = PolicyReviewSlaDays;
        DecisionSlaDays = PolicyDecisionSlaDays;
        RequirePilotForUrgent = PolicyRequirePilotForUrgent;
        RewardPolicyDescription = PolicyRewardDescription;

        AvailableEmployees = await (
            from membership in db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
            where membership.CompanyId == db.CurrentCompanyId && membership.IsActive && membership.UserId != UserId
            orderby user.DisplayName
            select new EmployeeOption(user.Id, user.DisplayName))
            .Take(500).ToListAsync(ct);

        IQueryable<EmployeeSuggestion> metricQuery = db.EmployeeSuggestions.AsNoTracking();
        if (!CanReview && !CanVerifyFinance && !CanApproveReward)
            metricQuery = metricQuery.Where(x => x.SubmittedByUserId == UserId
                || x.Contributors.Any(contributor => contributor.UserId == UserId));

        var now = DateTime.UtcNow;
        TotalCount = await metricQuery.CountAsync(ct);
        SubmittedCount = await metricQuery.CountAsync(x => x.Status == SuggestionStatus.Submitted, ct);
        InProgressCount = await metricQuery.CountAsync(x => x.Status == SuggestionStatus.UnderReview
            || x.Status == SuggestionStatus.Approved || x.Status == SuggestionStatus.Pilot
            || x.Status == SuggestionStatus.BenefitVerification || x.Status == SuggestionStatus.BenefitVerified
            || x.Status == SuggestionStatus.RewardPending, ct);
        ImplementedCount = await metricQuery.CountAsync(x => x.Status == SuggestionStatus.Implemented
            || x.Status == SuggestionStatus.Closed, ct);
        OverdueReviewCount = await metricQuery.CountAsync(x => x.Status == SuggestionStatus.Submitted && x.ReviewDueAtUtc < now, ct);
        OverdueDecisionCount = await metricQuery.CountAsync(x => x.Status == SuggestionStatus.UnderReview && x.DecisionDueAtUtc < now, ct);
        var metricSuggestionIds = metricQuery.Select(x => x.Id);
        PendingEffectivenessCount = await db.SuggestionEffectivenessReviews
            .CountAsync(x => x.Status == SuggestionEffectivenessStatus.Pending && metricSuggestionIds.Contains(x.SuggestionId), ct);
        OverdueEffectivenessCount = await db.SuggestionEffectivenessReviews
            .CountAsync(x => x.Status == SuggestionEffectivenessStatus.Pending && x.DueAtUtc < now
                && metricSuggestionIds.Contains(x.SuggestionId), ct);
        VerifiedNetBenefitTotal = await metricQuery
            .Where(x => x.BenefitVerifiedAtUtc != null && x.VerifiedNetBenefit != null)
            .SumAsync(x => (decimal?)x.VerifiedNetBenefit, ct) ?? 0;
        ActiveEmployeeCount = await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .CountAsync(x => x.CompanyId == db.CurrentCompanyId && x.IsActive, ct);
        var visibleSuggestionIds = metricQuery.Select(x => x.Id);
        var activeParticipants =
            from contributor in db.SuggestionContributors.AsNoTracking()
            join membership in db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                on new { contributor.CompanyId, contributor.UserId } equals new { membership.CompanyId, membership.UserId }
            where membership.IsActive && visibleSuggestionIds.Contains(contributor.SuggestionId)
            select contributor.UserId;
        ParticipantCount = await activeParticipants.Distinct().CountAsync(ct);
        ParticipationRate = ActiveEmployeeCount == 0 ? 0 : Math.Round(ParticipantCount * 100m / ActiveEmployeeCount, 1);

        IQueryable<EmployeeSuggestion> suggestionsQuery = db.Set<EmployeeSuggestion>().AsNoTracking().AsSplitQuery()
            .Include(x => x.Contributors).Include(x => x.Events)
            .Include(x => x.ReviewVotes).Include(x => x.EffectivenessReviews);
        if (!CanReview && !CanVerifyFinance && !CanApproveReward)
            suggestionsQuery = suggestionsQuery.Where(x => x.SubmittedByUserId == UserId
                || x.Contributors.Any(contributor => contributor.UserId == UserId));
        if (!string.IsNullOrWhiteSpace(SearchTerm))
        {
            var term = SearchTerm.Trim();
            suggestionsQuery = suggestionsQuery.Where(x => x.Title.Contains(term) || x.TrackingCode.Contains(term) || x.ProblemStatement.Contains(term));
        }
        if (Enum.TryParse<SuggestionStatus>(StatusFilter, true, out var statusFilter) && Enum.IsDefined(statusFilter))
            suggestionsQuery = suggestionsQuery.Where(x => x.Status == statusFilter);

        suggestionsQuery = CurrentStage switch
        {
            "my" => suggestionsQuery.Where(x => x.SubmittedByUserId == UserId
                || x.Contributors.Any(contributor => contributor.UserId == UserId)),
            "submit" => suggestionsQuery.Where(x => false),
            "committee" => suggestionsQuery.Where(x => x.Status == SuggestionStatus.Submitted
                || x.Status == SuggestionStatus.UnderReview),
            "pilots" => suggestionsQuery.Where(x => x.Status == SuggestionStatus.Approved
                || x.Status == SuggestionStatus.Pilot),
            "finance" => suggestionsQuery.Where(x => x.Status == SuggestionStatus.BenefitVerification
                || x.Status == SuggestionStatus.BenefitVerified || x.Status == SuggestionStatus.RewardPending),
            "implementation" => suggestionsQuery.Where(x => x.Status == SuggestionStatus.Implemented
                || x.Status == SuggestionStatus.Closed),
            _ => suggestionsQuery
        };

        FilteredCount = await suggestionsQuery.CountAsync(ct);
        TotalPages = Math.Max(1, (int)Math.Ceiling(FilteredCount / (double)PageSize));
        PageNumber = Math.Clamp(PageNumber, 1, TotalPages);
        Items = await suggestionsQuery
            .OrderByDescending(x => x.IsUrgent).ThenByDescending(x => x.SubmittedAtUtc)
            .Skip((PageNumber - 1) * PageSize).Take(PageSize).ToListAsync(ct);
    }
}
