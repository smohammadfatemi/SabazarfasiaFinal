using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public class DetailsModel(PortalDbContext db) : PageModel
{
    public sealed record MemberRow(string Id, string Name);
    public sealed record PhaseRow(int Id, string Name, string Description, int SequenceOrder,
        DateTime PlannedStart, DateTime PlannedEnd, DateTime? ActualStart, DateTime? ActualEnd,
        int ProgressPercent, string Status, string OwnerName);
    public sealed record MilestoneRow(int Id, string Title, string Description, DateTime PlannedAt,
        DateTime? CompletedAt, string OwnerName, string? PhaseName);
    public sealed record RiskRow(int Id, string Title, string Description, int Probability, int Impact,
        string ResponsePlan, string OwnerName, string Status, DateTime? ReviewAt);
    public sealed record BaselineRow(int Id, int Version, string Name, DateTime Start, DateTime? End,
        decimal Budget, string Currency, DateTime CreatedAt, bool IsCurrent, string Notes);
    public sealed record ReportRow(int Id, DateTime ReportDate, int PlannedPercent, int ActualPercent,
        decimal ActualCost, string Currency, string Notes, string ReporterName);
    public sealed record TaskRow(int Id, string Title, string Assignee, DateTime? DueAt, string Status, string Priority);

    public int Id { get; private set; }
    public string ProjectName { get; private set; } = "";
    public string ProjectSummary { get; private set; } = "";
    public string OwnerName { get; private set; } = "";
    public DateTime ProjectStart { get; private set; }
    public DateTime? ProjectEnd { get; private set; }
    public int ProgressPercent { get; private set; }
    public string ProjectStatus { get; private set; } = "";
    public bool CanManage { get; private set; }
    public IReadOnlyList<MemberRow> Members { get; private set; } = [];
    public IReadOnlyList<PhaseRow> Phases { get; private set; } = [];
    public IReadOnlyList<MilestoneRow> Milestones { get; private set; } = [];
    public IReadOnlyList<RiskRow> Risks { get; private set; } = [];
    public IReadOnlyList<BaselineRow> Baselines { get; private set; } = [];
    public IReadOnlyList<ReportRow> Reports { get; private set; } = [];
    public IReadOnlyList<TaskRow> Tasks { get; private set; } = [];
    public decimal PlannedValue { get; private set; }
    public decimal EarnedValue { get; private set; }
    public decimal ActualCost { get; private set; }
    public decimal? SchedulePerformanceIndex { get; private set; }
    public decimal? CostPerformanceIndex { get; private set; }
    public decimal ScheduleVariance => EarnedValue - PlannedValue;
    public decimal CostVariance => EarnedValue - ActualCost;
    public string CurrencyCode { get; private set; } = "IRR";
    public string? Notice { get; private set; }

    [BindProperty] public string PhaseName { get; set; } = "";
    [BindProperty] public string PhaseDescription { get; set; } = "";
    [BindProperty] public DateTime PhaseStart { get; set; } = DateTime.Today;
    [BindProperty] public DateTime PhaseEnd { get; set; } = DateTime.Today.AddDays(7);
    [BindProperty] public string PhaseOwnerId { get; set; } = "";
    [BindProperty] public string MilestoneTitle { get; set; } = "";
    [BindProperty] public string MilestoneDescription { get; set; } = "";
    [BindProperty] public DateTime MilestoneDate { get; set; } = DateTime.Today;
    [BindProperty] public int? MilestonePhaseId { get; set; }
    [BindProperty] public string MilestoneOwnerId { get; set; } = "";
    [BindProperty] public string RiskTitle { get; set; } = "";
    [BindProperty] public string RiskDescription { get; set; } = "";
    [BindProperty] public int RiskProbability { get; set; } = 3;
    [BindProperty] public int RiskImpact { get; set; } = 3;
    [BindProperty] public string RiskResponsePlan { get; set; } = "";
    [BindProperty] public string RiskOwnerId { get; set; } = "";
    [BindProperty] public DateTime? RiskReviewAt { get; set; }
    [BindProperty] public string BaselineName { get; set; } = "خط مبنای اولیه";
    [BindProperty] public DateTime BaselineStart { get; set; } = DateTime.Today;
    [BindProperty] public DateTime? BaselineEnd { get; set; }
    [BindProperty] public decimal BaselineBudget { get; set; }
    [BindProperty] public string BaselineCurrency { get; set; } = "IRR";
    [BindProperty] public string BaselineNotes { get; set; } = "";
    [BindProperty] public DateTime ReportDate { get; set; } = DateTime.Today;
    [BindProperty] public int PlannedPercent { get; set; }
    [BindProperty] public int ActualPercent { get; set; }
    [BindProperty] public decimal ReportActualCost { get; set; }
    [BindProperty] public string ReportCurrency { get; set; } = "IRR";
    [BindProperty] public string ReportNotes { get; set; } = "";
    [BindProperty] public int PhaseId { get; set; }
    [BindProperty] public int PhaseProgress { get; set; }
    [BindProperty] public string PhaseStatus { get; set; } = "برنامه‌ریزی‌شده";
    [BindProperty] public int MilestoneId { get; set; }
    [BindProperty] public int RiskId { get; set; }
    [BindProperty] public string RiskStatus { get; set; } = "باز";

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task<string?> ActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not int companyId) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.CompanyId == companyId && m.UserId == UserId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync();
    }

    private async Task<bool> IsProjectMemberAsync(int projectId, string userId)
        => await db.ProjectMembers.AnyAsync(m => m.ProjectId == projectId && m.UserId == userId);

    private async Task<bool> IsActiveProjectMemberAsync(int projectId, string userId)
    {
        var activeCompanyMember = db.CurrentCompanyId is int companyId &&
            await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
                .AnyAsync(m => m.CompanyId == companyId && m.UserId == userId && m.IsActive);
        return activeCompanyMember && await IsProjectMemberAsync(projectId, userId);
    }

    private async Task<(WorkProject? Project, IActionResult? Error)> GetWritableProjectAsync(int id)
    {
        var role = await ActiveRoleAsync();
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is null) return (null, Forbid());
        var project = await db.Projects.FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return (null, NotFound());
        var manager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        if (!manager && project.OwnerId != UserId) return (null, Forbid());
        return (project, null);
    }

    private static bool ValidText(string? value, int maxLength)
        => !string.IsNullOrWhiteSpace(value) && value.Trim().Length <= maxLength;

    private async Task LoadAsync(int id)
    {
        Id = id;
        var project = await db.Projects.AsNoTracking().FirstOrDefaultAsync(p => p.Id == id);
        if (project is null) return;
        var role = await ActiveRoleAsync();
        var manager = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        var isMember = !string.IsNullOrWhiteSpace(UserId) && await IsProjectMemberAsync(id, UserId!);
        if (!manager && project.OwnerId != UserId && !isMember) return;
        CanManage = manager || project.OwnerId == UserId;
        ProjectName = project.Name;
        ProjectSummary = project.Summary;
        ProjectStart = project.DateStart;
        ProjectEnd = project.DateEnd;
        ProgressPercent = project.ProgressPercent;
        ProjectStatus = project.Status;

        var memberIds = await db.ProjectMembers.AsNoTracking().Where(m => m.ProjectId == id)
            .Select(m => m.UserId).Distinct().ToListAsync();
        if (!memberIds.Contains(project.OwnerId)) memberIds.Add(project.OwnerId);
        var users = await db.Users.AsNoTracking().Where(u => memberIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        Members = memberIds.Select(uid => new MemberRow(uid, users.GetValueOrDefault(uid, "کاربر نامشخص")))
            .OrderBy(x => x.Name).ToList();
        OwnerName = users.GetValueOrDefault(project.OwnerId, "کاربر نامشخص");

        var phases = await db.ProjectPhases.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderBy(x => x.SequenceOrder).ThenBy(x => x.PlannedStart).ToListAsync();
        Phases = phases.Select(x => new PhaseRow(x.Id, x.Name, x.Description, x.SequenceOrder,
            x.PlannedStart, x.PlannedEnd, x.ActualStart, x.ActualEnd, x.ProgressPercent, x.Status,
            users.GetValueOrDefault(x.OwnerUserId, "کاربر نامشخص"))).ToList();

        var milestones = await db.ProjectMilestones.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderBy(x => x.PlannedAt).ToListAsync();
        Milestones = milestones.Select(x => new MilestoneRow(x.Id, x.Title, x.Description, x.PlannedAt,
            x.CompletedAt, users.GetValueOrDefault(x.OwnerUserId, "کاربر نامشخص"),
            phases.FirstOrDefault(p => p.Id == x.PhaseId)?.Name)).ToList();

        var risks = await db.ProjectRisks.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderByDescending(x => x.Impact * x.Probability).ThenBy(x => x.ReviewAt).ToListAsync();
        Risks = risks.Select(x => new RiskRow(x.Id, x.Title, x.Description, x.Probability, x.Impact,
            x.ResponsePlan, users.GetValueOrDefault(x.OwnerUserId, "کاربر نامشخص"), x.Status, x.ReviewAt)).ToList();

        var baselines = await db.ProjectBaselines.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderByDescending(x => x.Version).ToListAsync();
        Baselines = baselines.Select(x => new BaselineRow(x.Id, x.Version, x.Name, x.BaselineStart,
            x.BaselineEnd, x.ApprovedBudget, x.CurrencyCode, x.CreatedAtUtc, x.IsCurrent, x.Notes)).ToList();
        var current = baselines.FirstOrDefault(x => x.IsCurrent);
        var latestReport = await db.ProjectProgressReports.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderByDescending(x => x.ReportDate).ThenByDescending(x => x.Id).FirstOrDefaultAsync();
        if (current is not null)
        {
            CurrencyCode = current.CurrencyCode;
            if (latestReport is not null)
            {
                PlannedValue = current.ApprovedBudget * latestReport.PlannedPercent / 100m;
                EarnedValue = current.ApprovedBudget * latestReport.ActualPercent / 100m;
                ActualCost = latestReport.ActualCost;
                if (PlannedValue > 0) SchedulePerformanceIndex = EarnedValue / PlannedValue;
                if (ActualCost > 0) CostPerformanceIndex = EarnedValue / ActualCost;
            }
        }
        var reports = await db.ProjectProgressReports.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderByDescending(x => x.ReportDate).ThenByDescending(x => x.Id).Take(20).ToListAsync();
        var reporterIds = reports.Select(x => x.ReportedByUserId).Distinct().ToList();
        var reporters = await db.Users.AsNoTracking().Where(u => reporterIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        Reports = reports.Select(x => new ReportRow(x.Id, x.ReportDate, x.PlannedPercent, x.ActualPercent,
            x.ActualCost, x.CurrencyCode, x.Notes, reporters.GetValueOrDefault(x.ReportedByUserId, "کاربر نامشخص"))).ToList();
        var tasks = await db.ProjectTasks.AsNoTracking().Where(x => x.ProjectId == id)
            .OrderBy(x => x.DueAt).ToListAsync();
        var taskUserIds = tasks.Select(x => x.AssigneeId).Distinct().ToList();
        var taskUsers = await db.Users.AsNoTracking().Where(u => taskUserIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.DisplayName);
        Tasks = tasks.Select(x => new TaskRow(x.Id, x.Title,
            taskUsers.GetValueOrDefault(x.AssigneeId, "کاربر نامشخص"), x.DueAt, x.Status, x.Priority.ToString())).ToList();
    }

    public async Task<IActionResult> OnGetLiveDataAsync(int id)
    {
        var pageResult = await OnGetAsync(id);
        if (pageResult is not PageResult) return pageResult;
        var end = ProjectEnd?.Date ?? (Phases.Count > 0 ? Phases.Max(x => x.PlannedEnd.Date) : ProjectStart.Date.AddDays(1));
        return new JsonResult(new {
            page = "project-gantt",
            projectDays = Math.Max(1, (end - ProjectStart.Date).TotalDays + 1),
            ganttPhases = Phases.Select(x => new {
                name = x.Name,
                offsetDays = Math.Max(0, (x.PlannedStart.Date - ProjectStart.Date).TotalDays),
                durationDays = Math.Max(1, (x.PlannedEnd.Date - x.PlannedStart.Date).TotalDays + 1),
                progressPercent = x.ProgressPercent
            })
        });
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (await ActiveRoleAsync() is null && !User.IsInRole("SuperAdmin")) return Forbid();
        await LoadAsync(id);
        if (string.IsNullOrEmpty(ProjectName)) return NotFound();
        return Page();
    }

    public async Task<IActionResult> OnPostAddPhaseAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (!ValidText(PhaseName, 140) || PhaseDescription?.Length > 2000 ||
            PhaseEnd.Date < PhaseStart.Date || string.IsNullOrWhiteSpace(PhaseOwnerId) ||
            !await IsActiveProjectMemberAsync(id, PhaseOwnerId))
            return BadRequest("اطلاعات فاز معتبر نیست یا مسئول انتخاب‌شده عضو فعال تیم پروژه نیست.");
        var order = (await db.ProjectPhases.Where(x => x.ProjectId == id).Select(x => (int?)x.SequenceOrder).MaxAsync() ?? 0) + 1;
        db.ProjectPhases.Add(new ProjectPhase
        {
            CompanyId = db.CurrentCompanyId!.Value, ProjectId = id, Name = PhaseName.Trim(),
            Description = (PhaseDescription ?? "").Trim(), SequenceOrder = order,
            PlannedStart = PhaseStart.Date, PlannedEnd = PhaseEnd.Date, OwnerUserId = PhaseOwnerId,
            ProgressPercent = 0, Status = "برنامه‌ریزی‌شده"
        });
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId.Value, UserId = UserId!,
            ActionKey = "project.phase.created", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"فاز «{PhaseName.Trim()}» به پروژه «{project!.Name}» افزوده شد." });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddMilestoneAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (!ValidText(MilestoneTitle, 160) || MilestoneDescription?.Length > 1000 ||
            string.IsNullOrWhiteSpace(MilestoneOwnerId) || !await IsActiveProjectMemberAsync(id, MilestoneOwnerId))
            return BadRequest("اطلاعات نقطه عطف معتبر نیست.");
        if (MilestonePhaseId.HasValue && !await db.ProjectPhases.AnyAsync(x => x.Id == MilestonePhaseId && x.ProjectId == id))
            return BadRequest("فاز انتخاب‌شده متعلق به این پروژه نیست.");
        db.ProjectMilestones.Add(new ProjectMilestone { CompanyId = db.CurrentCompanyId!.Value,
            ProjectId = id, PhaseId = MilestonePhaseId, Title = MilestoneTitle.Trim(),
            Description = (MilestoneDescription ?? "").Trim(), PlannedAt = MilestoneDate.Date,
            OwnerUserId = MilestoneOwnerId });
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId.Value, UserId = UserId!,
            ActionKey = "project.milestone.created", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"نقطه عطف «{MilestoneTitle.Trim()}» برای پروژه «{project!.Name}» ثبت شد." });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddRiskAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (!ValidText(RiskTitle, 160) || RiskDescription?.Length > 2000 ||
            RiskResponsePlan?.Length > 2000 || RiskProbability is < 1 or > 5 || RiskImpact is < 1 or > 5 ||
            string.IsNullOrWhiteSpace(RiskOwnerId) || !await IsActiveProjectMemberAsync(id, RiskOwnerId))
            return BadRequest("اطلاعات ریسک معتبر نیست.");
        db.ProjectRisks.Add(new ProjectRisk { CompanyId = db.CurrentCompanyId!.Value, ProjectId = id,
            Title = RiskTitle.Trim(), Description = (RiskDescription ?? "").Trim(),
            Probability = RiskProbability, Impact = RiskImpact, ResponsePlan = (RiskResponsePlan ?? "").Trim(),
            OwnerUserId = RiskOwnerId, ReviewAt = RiskReviewAt?.Date, Status = "باز" });
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId.Value, UserId = UserId!,
            ActionKey = "project.risk.created", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"ریسک «{RiskTitle.Trim()}» برای پروژه «{project!.Name}» ثبت شد." });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCaptureBaselineAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (!ValidText(BaselineName, 140) || BaselineNotes?.Length > 2000 ||
            BaselineBudget < 0 || (BaselineEnd.HasValue && BaselineEnd.Value.Date < BaselineStart.Date) ||
            BaselineCurrency?.Length != 3 || !BaselineCurrency.All(char.IsLetter))
            return BadRequest("اطلاعات خط مبنا معتبر نیست.");
        var establishedCurrency = await db.ProjectBaselines.AsNoTracking()
            .Select(x => x.CurrencyCode).FirstOrDefaultAsync();
        if (establishedCurrency is not null &&
            !string.Equals(establishedCurrency, BaselineCurrency, StringComparison.OrdinalIgnoreCase))
            return BadRequest("برای جلوگیری از محاسبه نادرست شاخص‌های هزینه، واحد پول پروژه پس از ثبت اولین خط مبنا قابل تغییر نیست.");
        await using var tx = await db.Database.BeginTransactionAsync();
        var currentRows = await db.ProjectBaselines.Where(x => x.ProjectId == id && x.IsCurrent).ToListAsync();
        foreach (var old in currentRows) old.IsCurrent = false;
        await db.SaveChangesAsync();
        var version = (await db.ProjectBaselines.Where(x => x.ProjectId == id)
            .Select(x => (int?)x.Version).MaxAsync() ?? 0) + 1;
        db.ProjectBaselines.Add(new ProjectBaseline { CompanyId = db.CurrentCompanyId!.Value,
            ProjectId = id, Version = version, Name = BaselineName.Trim(),
            BaselineStart = BaselineStart.Date, BaselineEnd = BaselineEnd?.Date,
            ApprovedBudget = BaselineBudget, CurrencyCode = BaselineCurrency.ToUpperInvariant(),
            Notes = (BaselineNotes ?? "").Trim(), CreatedByUserId = UserId!, IsCurrent = true });
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId.Value, UserId = UserId!,
            ActionKey = "project.baseline.captured", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"خط مبنای نسخه {version} برای پروژه «{project!.Name}» ثبت شد." });
        await db.SaveChangesAsync();
        await tx.CommitAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostAddProgressReportAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (PlannedPercent is < 0 or > 100 || ActualPercent is < 0 or > 100 ||
            ReportActualCost < 0 || ReportNotes?.Length > 2000 ||
            ReportCurrency?.Length != 3 || !ReportCurrency.All(char.IsLetter))
            return BadRequest("مقادیر گزارش پیشرفت معتبر نیست.");
        var currentBaseline = await db.ProjectBaselines.AsNoTracking()
            .FirstOrDefaultAsync(x => x.ProjectId == id && x.IsCurrent);
        if (currentBaseline is null)
            return BadRequest("قبل از ثبت گزارش کنترل پروژه، ابتدا خط مبنای مصوب را ثبت کنید.");
        if (!string.Equals(ReportCurrency, currentBaseline.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            return BadRequest("واحد پول گزارش باید با واحد پول خط مبنای جاری یکسان باشد.");
        var latestReport = await db.ProjectProgressReports.AsNoTracking()
            .Where(x => x.ProjectId == id)
            .OrderByDescending(x => x.ReportDate).ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync();
        if (latestReport is not null && ReportDate.Date < latestReport.ReportDate.Date)
            return BadRequest("گزارش جدید نمی‌تواند تاریخ قدیمی‌تر از آخرین گزارش ثبت‌شده داشته باشد.");
        if (latestReport is not null && ReportActualCost < latestReport.ActualCost)
            return BadRequest("هزینه واقعی تجمعی نمی‌تواند از آخرین گزارش دوره کمتر باشد.");
        db.ProjectProgressReports.Add(new ProjectProgressReport { CompanyId = db.CurrentCompanyId!.Value,
            ProjectId = id, ReportDate = ReportDate.Date, PlannedPercent = PlannedPercent,
            ActualPercent = ActualPercent, ActualCost = ReportActualCost,
            CurrencyCode = ReportCurrency.ToUpperInvariant(), Notes = (ReportNotes ?? "").Trim(),
            ReportedByUserId = UserId! });
        project!.ProgressPercent = ActualPercent;
        project.Status = ActualPercent >= 100 ? "تکمیل‌شده" : ActualPercent > 0 ? "در حال انجام" : project.Status;
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId.Value, UserId = UserId!,
            ActionKey = "project.progress.reported", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"گزارش پیشرفت پروژه «{project.Name}» ثبت شد؛ پیشرفت واقعی {ActualPercent} درصد." });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostUpdatePhaseAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (PhaseProgress is < 0 or > 100 || PhaseStatus is not ("برنامه‌ریزی‌شده" or "در حال اجرا" or "متوقف" or "تکمیل‌شده"))
            return BadRequest("وضعیت یا درصد پیشرفت فاز معتبر نیست.");
        var phase = await db.ProjectPhases.FirstOrDefaultAsync(x => x.Id == PhaseId && x.ProjectId == id);
        if (phase is null) return NotFound();
        phase.ProgressPercent = PhaseStatus == "تکمیل‌شده" ? 100 : PhaseProgress;
        phase.Status = PhaseStatus;
        if (PhaseStatus == "در حال اجرا" && phase.ActualStart is null) phase.ActualStart = DateTime.UtcNow.Date;
        if (PhaseStatus == "تکمیل‌شده")
        {
            if (phase.ActualStart is null) phase.ActualStart = DateTime.UtcNow.Date;
            phase.ActualEnd = DateTime.UtcNow.Date;
        }
        else phase.ActualEnd = null;
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId!.Value, UserId = UserId!,
            ActionKey = "project.phase.progress.updated", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"پیشرفت فاز «{phase.Name}» در پروژه «{project!.Name}» به {phase.ProgressPercent} درصد رسید." });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostCompleteMilestoneAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        var milestone = await db.ProjectMilestones.FirstOrDefaultAsync(x => x.Id == MilestoneId && x.ProjectId == id);
        if (milestone is null) return NotFound();
        if (milestone.CompletedAt is null)
        {
            milestone.CompletedAt = DateTime.UtcNow;
            db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId!.Value, UserId = UserId!,
                ActionKey = "project.milestone.completed", EntityType = "WorkProject", EntityId = id.ToString(),
                Description = $"نقطه عطف «{milestone.Title}» در پروژه «{project!.Name}» تکمیل شد." });
            await db.SaveChangesAsync();
        }
        return RedirectToPage(new { id });
    }

    public async Task<IActionResult> OnPostUpdateRiskStatusAsync(int id)
    {
        var (project, error) = await GetWritableProjectAsync(id);
        if (error is not null) return error;
        if (RiskStatus is not ("باز" or "در حال اقدام" or "محقق‌شده" or "بسته")) return BadRequest("وضعیت ریسک معتبر نیست.");
        var risk = await db.ProjectRisks.FirstOrDefaultAsync(x => x.Id == RiskId && x.ProjectId == id);
        if (risk is null) return NotFound();
        var previous = risk.Status;
        risk.Status = RiskStatus;
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = db.CurrentCompanyId!.Value, UserId = UserId!,
            ActionKey = "project.risk.status.updated", EntityType = "WorkProject", EntityId = id.ToString(),
            Description = $"وضعیت ریسک «{risk.Title}» در پروژه «{project!.Name}» از «{previous}» به «{RiskStatus}» تغییر کرد." });
        await db.SaveChangesAsync();
        return RedirectToPage(new { id });
    }
}
