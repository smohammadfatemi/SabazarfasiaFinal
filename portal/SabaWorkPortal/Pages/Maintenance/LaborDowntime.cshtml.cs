using System.Data;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Maintenance;

[Authorize]
public sealed class LaborDowntimeModel(PortalDbContext db) : PageModel
{
    public sealed record WorkOption(long Id, string Number, string Asset, MaintenanceWorkOrderStatus Status);
    public sealed record EmployeeOption(string Id, string Name);
    public sealed record LaborRow(string WorkOrder, string Employee, string Activity, decimal Minutes, decimal Cost, string Currency, DateTime Started);
    public sealed record DowntimeRow(string WorkOrder, string Reason, string Category, decimal Minutes, decimal Impact, decimal Cost, string Currency, DateTime Started);

    public IReadOnlyList<WorkOption> WorkOrders { get; private set; } = [];
    public IReadOnlyList<EmployeeOption> Employees { get; private set; } = [];
    public IReadOnlyList<LaborRow> LaborEntries { get; private set; } = [];
    public IReadOnlyList<DowntimeRow> DowntimeEntries { get; private set; } = [];
    public string? Notice { get; private set; }

    [BindProperty] public long WorkOrderId { get; set; }
    [BindProperty] public string EmployeeUserId { get; set; } = "";
    [BindProperty] public string Activity { get; set; } = "";
    [BindProperty] public DateTime LaborStart { get; set; }
    [BindProperty] public DateTime LaborEnd { get; set; }
    [BindProperty] public string LaborCurrency { get; set; } = "IRR";

    [BindProperty] public long DowntimeWorkOrderId { get; set; }
    [BindProperty] public string Reason { get; set; } = "";
    [BindProperty] public string DowntimeCategory { get; set; } = "Breakdown";
    [BindProperty] public DateTime DowntimeStart { get; set; }
    [BindProperty] public DateTime DowntimeEnd { get; set; }
    [BindProperty] public decimal ProductionImpactMinutes { get; set; }
    [BindProperty] public string DowntimeCurrency { get; set; } = "IRR";

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<bool> CanRecordAsync()
    {
        if (CompanyId <= 0 || UserId.Length == 0) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        return await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
            x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive &&
            (x.Role == "CompanyAdmin" || x.Role == "ProductionManager" ||
             x.Role == "WarehouseManager" || x.Role == "Technician" || x.Role == "QualityManager"));
    }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanRecordAsync()) return Forbid();
        Notice = TempData["MaintenanceLaborNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostLaborAsync()
    {
        if (!await CanRecordAsync()) return Forbid();
        Activity = (Activity ?? "").Trim();
        EmployeeUserId = (EmployeeUserId ?? "").Trim();
        if (Activity.Length is < 2 or > 120 || EmployeeUserId.Length is < 1 or > 450 ||
            LaborStart == default || LaborEnd <= LaborStart || LaborEnd > DateTime.Now.AddMinutes(5))
            return await InvalidAsync("اطلاعات ثبت نفرساعت معتبر نیست.");

        var work = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x =>
            x.Id == WorkOrderId && x.Status == MaintenanceWorkOrderStatus.InProgress);
        if (work is null) return await InvalidAsync("فقط برای دستورکار در حال اجرا می‌توان نفرساعت ثبت کرد.");
        if (work.ProductionOrderId.HasValue && !await db.ProductionOrders.AnyAsync(x => x.CompanyId == CompanyId && x.Id == work.ProductionOrderId.Value && (x.Status == ProductionOrderStatus.Planned || x.Status == ProductionOrderStatus.InProgress)))
            return await InvalidAsync("The linked production order is no longer active; maintenance costs cannot be posted to a closed order.");

        var member = await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
            x.CompanyId == CompanyId && x.UserId == EmployeeUserId && x.IsActive);
        if (!member) return await InvalidAsync("نیروی انتخاب‌شده عضو فعال شرکت نیست.");

        DateTime laborStartUtc, laborEndUtc;
        try
        {
            laborStartUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(LaborStart, DateTimeKind.Unspecified), TimeZoneInfo.Local);
            laborEndUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(LaborEnd, DateTimeKind.Unspecified), TimeZoneInfo.Local);
        }
        catch (ArgumentException) { return await InvalidAsync("Invalid local time or daylight-saving transition."); }
        if (laborEndUtc > DateTime.UtcNow.AddMinutes(5)) return await InvalidAsync("Labor end time cannot be in the future.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var overlaps = await db.MaintenanceWorkOrderLaborEntries.AnyAsync(x =>
            x.CompanyId == CompanyId && x.EmployeeUserId == EmployeeUserId && x.StartedAtUtc < laborEndUtc && x.EndedAtUtc > laborStartUtc);
        if (overlaps) return await InvalidAsync("This employee already has a labor entry in the selected time window.");
        var minutes = (decimal)(laborEndUtc - laborStartUtc).TotalMinutes;
        if (minutes <= 0 || minutes > 1440m) return await InvalidAsync("مدت کار باید بین صفر تا ۲۴ ساعت باشد.");

        var rate = await db.ManufacturingCostRates.AsNoTracking()
            .Where(x => x.RateType == ManufacturingCostRateType.DirectLaborPerMinute &&
                        x.EffectiveFromUtc <= laborEndUtc)
            .OrderByDescending(x => x.EffectiveFromUtc).FirstOrDefaultAsync();
        var currency = NormalizeCurrency(LaborCurrency);
        var rateValue = rate?.UnitRate ?? 0m;
        if (work.ProductionOrderId.HasValue && (rate is null || rateValue <= 0m))
            return await InvalidAsync("A linked production order requires an effective positive direct-labor cost rate.");
        if (rate is not null && rate.CurrencyCode != currency)
            return await InvalidAsync($"The effective cost rate currency ({rate.CurrencyCode}) does not match the entry currency ({currency}).");
        var laborEntry = new MaintenanceWorkOrderLaborEntry
        {
            WorkOrderId = work.Id,
            EmployeeUserId = EmployeeUserId,
            Activity = Activity,
            Minutes = decimal.Round(minutes, 2),
            RatePerMinuteSnapshot = rateValue,
            CostAmount = decimal.Round(minutes * rateValue, 2),
            CurrencyCode = currency,
            StartedAtUtc = laborStartUtc,
            EndedAtUtc = laborEndUtc,
            RecordedByUserId = UserId
        };
        db.MaintenanceWorkOrderLaborEntries.Add(laborEntry);
        work.LaborMinutes += decimal.Round(minutes, 2);
        await db.SaveChangesAsync();
        if (work.ProductionOrderId.HasValue)
        {
            db.ProductionCostEntries.Add(new ProductionCostEntry
            {
                ProductionOrderId = work.ProductionOrderId.Value,
                Category = ProductionCostCategory.Labor,
                Amount = laborEntry.CostAmount,
                QuantitySnapshot = laborEntry.Minutes,
                UnitRateSnapshot = laborEntry.RatePerMinuteSnapshot,
                CostRateId = rate!.Id,
                SourceMaintenanceLaborEntryId = laborEntry.Id,
                CurrencyCode = laborEntry.CurrencyCode,
                Description = $"Maintenance {work.WorkOrderNumber}: labor - {Activity}",
                RecordedByUserId = UserId,
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        await tx.CommitAsync();
        TempData["MaintenanceLaborNotice"] = "نفرساعت ثبت شد؛ نرخ و مبلغ در زمان ثبت به‌صورت snapshot نگهداری شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDowntimeAsync()
    {
        if (!await CanRecordAsync()) return Forbid();
        Reason = (Reason ?? "").Trim();
        if (Reason.Length is < 3 or > 160 || DowntimeStart == default ||
            DowntimeEnd <= DowntimeStart || DowntimeEnd > DateTime.Now.AddMinutes(5) ||
            ProductionImpactMinutes < 0)
            return await InvalidAsync("اطلاعات توقف تجهیز معتبر نیست.");

        var work = await db.MaintenanceWorkOrders.SingleOrDefaultAsync(x =>
            x.Id == DowntimeWorkOrderId && x.Status == MaintenanceWorkOrderStatus.InProgress);
        if (work is null) return await InvalidAsync("توقف فقط به دستورکار در حال اجرا متصل می‌شود.");
        if (work.ProductionOrderId.HasValue && !await db.ProductionOrders.AnyAsync(x => x.CompanyId == CompanyId && x.Id == work.ProductionOrderId.Value && (x.Status == ProductionOrderStatus.Planned || x.Status == ProductionOrderStatus.InProgress)))
            return await InvalidAsync("The linked production order is no longer active; maintenance costs cannot be posted to a closed order.");

        DateTime downtimeStartUtc, downtimeEndUtc;
        try
        {
            downtimeStartUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(DowntimeStart, DateTimeKind.Unspecified), TimeZoneInfo.Local);
            downtimeEndUtc = TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(DowntimeEnd, DateTimeKind.Unspecified), TimeZoneInfo.Local);
        }
        catch (ArgumentException) { return await InvalidAsync("Invalid downtime time or daylight-saving transition."); }
        if (downtimeEndUtc > DateTime.UtcNow.AddMinutes(5)) return await InvalidAsync("Downtime end time cannot be in the future.");
        await using var downtimeTx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        var overlaps = await db.MaintenanceDowntimeEvents.AnyAsync(x =>
            x.WorkOrderId == work.Id && x.StartedAtUtc < downtimeEndUtc && x.EndedAtUtc > downtimeStartUtc);
        if (overlaps) return await InvalidAsync("An overlapping downtime event already exists for this work order.");
        var minutes = decimal.Round((decimal)(downtimeEndUtc - downtimeStartUtc).TotalMinutes, 2);
        if (minutes <= 0 || minutes > 10080m || ProductionImpactMinutes > minutes)
            return await InvalidAsync("مدت توقف یا اثر تولید خارج از محدوده معتبر است.");

        var rate = await db.ManufacturingCostRates.AsNoTracking()
            .Where(x => x.RateType == ManufacturingCostRateType.DowntimePerMinute &&
                        x.EffectiveFromUtc <= downtimeEndUtc)
            .OrderByDescending(x => x.EffectiveFromUtc).FirstOrDefaultAsync();
        var currency = NormalizeCurrency(DowntimeCurrency);
        var rateValue = rate?.UnitRate ?? 0m;
        if (work.ProductionOrderId.HasValue && (rate is null || rateValue <= 0m))
            return await InvalidAsync("A linked production order requires an effective positive downtime cost rate.");
        if (rate is not null && rate.CurrencyCode != currency)
            return await InvalidAsync($"The effective cost rate currency ({rate.CurrencyCode}) does not match the entry currency ({currency}).");
        var downtimeEvent = new MaintenanceDowntimeEvent
        {
            WorkOrderId = work.Id,
            Reason = Reason,
            DowntimeCategory = DowntimeCategory is "Planned" or "Breakdown" or "External" ? DowntimeCategory : "Breakdown",
            StartedAtUtc = downtimeStartUtc,
            EndedAtUtc = downtimeEndUtc,
            DowntimeMinutes = minutes,
            ProductionImpactMinutes = ProductionImpactMinutes,
            RatePerMinuteSnapshot = rateValue,
            CostAmount = decimal.Round(minutes * rateValue, 2),
            CurrencyCode = currency,
            RecordedByUserId = UserId
        };
        db.MaintenanceDowntimeEvents.Add(downtimeEvent);
        work.DowntimeMinutes += minutes;
        work.ProductionImpactMinutes += ProductionImpactMinutes;
        await db.SaveChangesAsync();
        if (work.ProductionOrderId.HasValue)
        {
            db.ProductionCostEntries.Add(new ProductionCostEntry
            {
                ProductionOrderId = work.ProductionOrderId.Value,
                Category = ProductionCostCategory.Machine,
                Amount = downtimeEvent.CostAmount,
                QuantitySnapshot = downtimeEvent.DowntimeMinutes,
                UnitRateSnapshot = downtimeEvent.RatePerMinuteSnapshot,
                CostRateId = rate!.Id,
                SourceMaintenanceDowntimeEventId = downtimeEvent.Id,
                CurrencyCode = downtimeEvent.CurrencyCode,
                Description = $"Maintenance {work.WorkOrderNumber}: downtime - {Reason}",
                RecordedByUserId = UserId,
                OccurredAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        await downtimeTx.CommitAsync();
        TempData["MaintenanceLaborNotice"] = "رخداد توقف و اثر تولید ثبت شد؛ نرخ و مبلغ به‌صورت snapshot نگهداری شد.";
        return RedirectToPage();
    }

    private static string NormalizeCurrency(string? value)
    {
        var c = (value ?? "IRR").Trim().ToUpperInvariant();
        return c.Length == 3 && c.All(char.IsAsciiLetter) ? c : "IRR";
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        TempData["MaintenanceLaborNotice"] = message;
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync()
    {
        Employees = await (from membership in db.CompanyMemberships.AsNoTracking()
                       join user in db.Users.AsNoTracking() on membership.UserId equals user.Id
                       where membership.CompanyId == CompanyId && membership.IsActive
                       orderby user.DisplayName, user.UserName
                       select new EmployeeOption(user.Id, user.DisplayName ?? user.UserName ?? user.Id)).ToListAsync();

        WorkOrders = await (from w in db.MaintenanceWorkOrders.AsNoTracking()
                            join a in db.MaintenanceAssets.AsNoTracking()
                              on new { w.CompanyId, Id = w.AssetId } equals new { a.CompanyId, Id = a.Id }
                            where w.Status == MaintenanceWorkOrderStatus.InProgress
                            orderby w.StartedAtUtc descending
                            select new WorkOption(w.Id, w.WorkOrderNumber, a.AssetCode + " — " + a.Name, w.Status))
            .Take(300).ToListAsync();

        LaborEntries = await (from l in db.MaintenanceWorkOrderLaborEntries.AsNoTracking()
                              join w in db.MaintenanceWorkOrders.AsNoTracking()
                                on new { l.CompanyId, Id = l.WorkOrderId } equals new { w.CompanyId, Id = w.Id }
                              join u in db.Users.AsNoTracking() on l.EmployeeUserId equals u.Id
                              orderby l.StartedAtUtc descending
                              select new LaborRow(w.WorkOrderNumber, u.DisplayName ?? u.UserName ?? l.EmployeeUserId,
                                  l.Activity, l.Minutes, l.CostAmount, l.CurrencyCode, l.StartedAtUtc))
            .Take(250).ToListAsync();

        DowntimeEntries = await (from d in db.MaintenanceDowntimeEvents.AsNoTracking()
                                 join w in db.MaintenanceWorkOrders.AsNoTracking()
                                   on new { d.CompanyId, Id = d.WorkOrderId } equals new { w.CompanyId, Id = w.Id }
                                 orderby d.StartedAtUtc descending
                                 select new DowntimeRow(w.WorkOrderNumber, d.Reason, d.DowntimeCategory,
                                     d.DowntimeMinutes, d.ProductionImpactMinutes, d.CostAmount, d.CurrencyCode, d.StartedAtUtc))
            .Take(250).ToListAsync();
    }
}