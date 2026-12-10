[Reading 207 lines from start (total: 207 lines, 0 remaining)]

﻿using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class PayrollManageModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<PortalPayrollPeriod> Periods { get; private set; } = [];
    public IReadOnlyList<PersonnelRecord> Employees { get; private set; } = [];
    public IReadOnlyList<PortalPayrollSlip> Slips { get; private set; } = [];
    public IReadOnlyList<PortalPayrollSlipLine> Lines { get; private set; } = [];
    public PortalPayrollPeriod? SelectedPeriod { get; private set; }
    public int? SelectedSlipId { get; private set; }
    public PortalPayrollSlip? SelectedSlip { get; private set; }
    public string? Message => TempData["PayrollManageMessage"] as string;
    public string? Error => TempData["PayrollManageError"] as string;

    [BindProperty] public int PersianYear { get; set; } = new PersianCalendar().GetYear(DateTime.Today);
    [BindProperty] public int PersianMonth { get; set; } = new PersianCalendar().GetMonth(DateTime.Today);
    [BindProperty] public int PeriodId { get; set; }
    [BindProperty] public int PersonnelId { get; set; }
    [BindProperty] public decimal BaseAmount { get; set; }
    [BindProperty] public decimal BenefitsTotal { get; set; }
    [BindProperty] public decimal DeductionsTotal { get; set; }
    [BindProperty] public decimal EmployerCostTotal { get; set; }
    [BindProperty] public decimal TaxAmount { get; set; }
    [BindProperty] public decimal EmployeeInsuranceAmount { get; set; }
    [BindProperty] public decimal EmployerInsuranceAmount { get; set; }
    [BindProperty] public decimal NetPay { get; set; }
    [BindProperty] public string? Notes { get; set; }
    [BindProperty] public int SlipId { get; set; }
    [BindProperty] public string LineTitle { get; set; } = "";
    [BindProperty] public string LineKind { get; set; } = "Benefit";
    [BindProperty] public decimal LineAmount { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> HasHrAccessAsync(CancellationToken ct)
    {
        if (db.CurrentCompanyId is not > 0 || string.IsNullOrWhiteSpace(UserId)) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking().AnyAsync(x =>
            x.UserId == UserId && x.CompanyId == db.CurrentCompanyId && x.IsActive &&
            (x.Role == "CompanyAdmin" || x.Role == "HRManager"), ct);
    }

    public async Task<IActionResult> OnGetAsync(int? periodId, int? slipId, CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        Periods = await db.PayrollPeriods.AsNoTracking().OrderByDescending(x => x.PersianYear)
            .ThenByDescending(x => x.PersianMonth).ToListAsync(ct);
        Employees = await db.Personnel.AsNoTracking()
            .Where(x => x.EmploymentStatus == PersonnelEmploymentStatus.Active && x.EmploymentStatusConfirmed)
            .OrderBy(x => x.EmployeeNumber).ToListAsync(ct);
        SelectedPeriod = periodId is > 0
            ? Periods.FirstOrDefault(x => x.Id == periodId.Value)
            : Periods.FirstOrDefault();
        if (periodId is > 0 && SelectedPeriod is null) return NotFound();
        if (SelectedPeriod is not null)
        {
            PeriodId = SelectedPeriod.Id;
            Slips = await db.PayrollSlips.AsNoTracking().Where(x => x.PeriodId == SelectedPeriod.Id)
                .OrderBy(x => x.EmployeeNumberSnapshot).ToListAsync(ct);
            if (slipId is > 0)
            {
                var selected = Slips.FirstOrDefault(x => x.Id == slipId.Value);
                if (selected is null) return NotFound();
                SelectedSlipId = selected.Id;
                SelectedSlip = selected;
                Lines = await db.PayrollSlipLines.AsNoTracking().Where(x => x.SlipId == selected.Id)
                    .OrderBy(x => x.Kind).ThenBy(x => x.Id).ToListAsync(ct);
            }
        }
        return Page();
    }

    public async Task<IActionResult> OnPostCreatePeriodAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        if (PersianYear is < 1300 or > 1600 || PersianMonth is < 1 or > 12)
            return Fail("Ø³Ø§Ù„ Ùˆ Ù…Ø§Ù‡ Ø´Ù…Ø³ÛŒ Ù…Ø¹ØªØ¨Ø± ÙˆØ§Ø±Ø¯ Ú©Ù†ÛŒØ¯.");
        var exists = await db.PayrollPeriods.AnyAsync(x => x.PersianYear == PersianYear && x.PersianMonth == PersianMonth, ct);
        if (exists) return Fail("Ø§ÛŒÙ† Ø¯ÙˆØ±Ù‡ Ø­Ù‚ÙˆÙ‚ Ù‚Ø¨Ù„Ø§Ù‹ Ø§ÛŒØ¬Ø§Ø¯ Ø´Ø¯Ù‡ Ø§Ø³Øª.");
        var pc = new PersianCalendar();
        var period = new PortalPayrollPeriod
        {
            PersianYear = PersianYear, PersianMonth = PersianMonth,
            PayDate = pc.ToDateTime(PersianYear, PersianMonth, 1, 0, 0, 0, 0),
            Status = "Open", CreatedByUserId = UserId
        };
        db.PayrollPeriods.Add(period);
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "Ø¯ÙˆØ±Ù‡ Ø­Ù‚ÙˆÙ‚ Ø§ÛŒØ¬Ø§Ø¯ Ø´Ø¯.";
        return RedirectToPage(new { periodId = period.Id });
    }

    public async Task<IActionResult> OnPostCreateSlipAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId) return Forbid();
        if (BaseAmount < 0 || BenefitsTotal < 0 || DeductionsTotal < 0 || EmployerCostTotal < 0 ||
            TaxAmount < 0 || EmployeeInsuranceAmount < 0 || EmployerInsuranceAmount < 0 || NetPay < 0)
            return Fail("Ù…Ø¨Ø§Ù„Øº ÙÛŒØ´ Ù†Ù…ÛŒâ€ŒØªÙˆØ§Ù†Ù†Ø¯ Ù…Ù†ÙÛŒ Ø¨Ø§Ø´Ù†Ø¯.");
        var period = await db.PayrollPeriods.SingleOrDefaultAsync(x => x.Id == PeriodId, ct);
        if (period is null) return NotFound();
        if (period.Status != "Open") return Fail("Ø¯ÙˆØ±Ù‡ Ø¨Ø³ØªÙ‡ Ø´Ø¯Ù‡ Ùˆ Ø§Ù…Ú©Ø§Ù† Ø«Ø¨Øª ÙÛŒØ´ Ø¬Ø¯ÛŒØ¯ Ù†Ø¯Ø§Ø±Ø¯.");
        var person = await db.Personnel.SingleOrDefaultAsync(x => x.Id == PersonnelId &&
            x.EmploymentStatus == PersonnelEmploymentStatus.Active && x.EmploymentStatusConfirmed, ct);
        if (person is null) return Fail("Ú©Ø§Ø±Ù…Ù†Ø¯ ÙØ¹Ø§Ù„ Ùˆ ØªØ£ÛŒÛŒØ¯Ø´Ø¯Ù‡ Ø§Ù†ØªØ®Ø§Ø¨ Ú©Ù†ÛŒØ¯.");
        if (await db.PayrollSlips.AnyAsync(x => x.PeriodId == PeriodId && x.PersonnelId == PersonnelId, ct))
            return Fail("Ø¨Ø±Ø§ÛŒ Ø§ÛŒÙ† Ú©Ø§Ø±Ù…Ù†Ø¯ Ø¯Ø± Ø§ÛŒÙ† Ø¯ÙˆØ±Ù‡ ÙÛŒØ´ Ø«Ø¨Øª Ø´Ø¯Ù‡ Ø§Ø³Øª.");
        db.PayrollSlips.Add(new PortalPayrollSlip
        {
            CompanyId = companyId, PeriodId = period.Id, PersonnelId = person.Id,
            EmployeeNumberSnapshot = person.EmployeeNumber,
            EmployeeNameSnapshot = (person.FirstName + " " + person.LastName).Trim(),
            BaseAmount = BaseAmount, BenefitsTotal = BenefitsTotal, DeductionsTotal = DeductionsTotal,
            EmployerCostTotal = EmployerCostTotal, TaxAmount = TaxAmount,
            EmployeeInsuranceAmount = EmployeeInsuranceAmount, EmployerInsuranceAmount = EmployerInsuranceAmount,
            NetPay = NetPay, Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            Status = "Draft", CreatedByUserId = UserId
        });
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "Ù¾ÛŒØ´â€ŒÙ†ÙˆÛŒØ³ ÙÛŒØ´ Ø§ÛŒØ¬Ø§Ø¯ Ø´Ø¯Ø› Ø¨Ø±Ø§ÛŒ ØªØ£ÛŒÛŒØ¯ Ø¨Ø§ÛŒØ¯ Ø±ÛŒØ² Ø§Ù‚Ù„Ø§Ù… Ø¨Ø§ Ø¬Ù…Ø¹â€ŒÙ‡Ø§ÛŒ ÙÛŒØ´ ØªØ·Ø¨ÛŒÙ‚ Ø¯Ø§Ø¯Ù‡ Ø´ÙˆÙ†Ø¯.";
        return RedirectToPage(new { periodId = PeriodId });
    }

    public async Task<IActionResult> OnPostAddLineAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        var slip = await db.PayrollSlips.SingleOrDefaultAsync(x => x.Id == SlipId, ct);
        if (slip is null) return NotFound();
        if (slip.Status != "Draft") return Fail("Ù¾Ø³ Ø§Ø² ØªØ£ÛŒÛŒØ¯ØŒ Ø§Ù‚Ù„Ø§Ù… ÙÛŒØ´ Ù‚Ø§Ø¨Ù„ ØªØºÛŒÛŒØ± Ù†ÛŒØ³ØªÙ†Ø¯.");
        LineTitle = (LineTitle ?? "").Trim();
        if (LineTitle.Length is < 2 or > 160 || LineAmount <= 0 ||
            LineKind is not ("Benefit" or "Deduction" or "EmployerCost"))
            return Fail("Ø´Ø±Ø­ØŒ Ù†ÙˆØ¹ Ùˆ Ù…Ø¨Ù„Øº Ø±Ø¯ÛŒÙ Ø±Ø§ ØµØ­ÛŒØ­ ÙˆØ§Ø±Ø¯ Ú©Ù†ÛŒØ¯.", slip.PeriodId, slip.Id);
        db.PayrollSlipLines.Add(new PortalPayrollSlipLine
        {
            CompanyId = slip.CompanyId, SlipId = slip.Id, Title = LineTitle,
            Kind = LineKind, Amount = LineAmount, CreatedByUserId = UserId
        });
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "Ø±Ø¯ÛŒÙ ÙÛŒØ´ Ø«Ø¨Øª Ø´Ø¯.";
        return RedirectToPage(new { periodId = slip.PeriodId, slipId = slip.Id });
    }

    public async Task<IActionResult> OnPostApproveAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        var slip = await db.PayrollSlips.SingleOrDefaultAsync(x => x.Id == SlipId, ct);
        if (slip is null) return NotFound();
        if (slip.Status != "Draft") return Fail("ÙˆØ¶Ø¹ÛŒØª Ø§ÛŒÙ† ÙÛŒØ´ Ø§Ø¬Ø§Ø²Ù‡ ØªØ£ÛŒÛŒØ¯ Ù†Ù…ÛŒâ€ŒØ¯Ù‡Ø¯.", slip.PeriodId, slip.Id);
        var lines = await db.PayrollSlipLines.Where(x => x.SlipId == slip.Id).ToListAsync(ct);
        var benefits = lines.Where(x => x.Kind == "Benefit").Sum(x => x.Amount);
        var deductions = lines.Where(x => x.Kind == "Deduction").Sum(x => x.Amount);
        var employer = lines.Where(x => x.Kind == "EmployerCost").Sum(x => x.Amount);
        if (benefits != slip.BenefitsTotal || deductions != slip.DeductionsTotal || employer != slip.EmployerCostTotal)
            return Fail("ØªØ£ÛŒÛŒØ¯ Ù†Ø´Ø¯: Ø¬Ù…Ø¹ Ø±ÛŒØ² Ù…Ø²Ø§ÛŒØ§ØŒ Ú©Ø³ÙˆØ±Ø§Øª Ùˆ Ù‡Ø²ÛŒÙ†Ù‡ Ú©Ø§Ø±ÙØ±Ù…Ø§ Ø¨Ø§ÛŒØ¯ Ø¯Ù‚ÛŒÙ‚Ø§Ù‹ Ø¨Ø§ Ø³Ø±Ø¢ÛŒÙ†Ø¯ ÙÛŒØ´ Ø¨Ø±Ø§Ø¨Ø± Ø¨Ø§Ø´Ø¯.", slip.PeriodId, slip.Id);
        slip.Status = "Approved";
        slip.ApprovedByUserId = UserId;
        slip.ApprovedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "ÙÛŒØ´ ØªØ£ÛŒÛŒØ¯ Ø´Ø¯.";
        return RedirectToPage(new { periodId = slip.PeriodId, slipId = slip.Id });
    }

    public async Task<IActionResult> OnPostIssueAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        var slip = await db.PayrollSlips.SingleOrDefaultAsync(x => x.Id == SlipId, ct);
        if (slip is null) return NotFound();
        if (slip.Status != "Approved") return Fail("ÙÙ‚Ø· ÙÛŒØ´ ØªØ£ÛŒÛŒØ¯Ø´Ø¯Ù‡ Ù‚Ø§Ø¨Ù„ ØµØ¯ÙˆØ± Ø§Ø³Øª.", slip.PeriodId, slip.Id);
        slip.Status = "Issued";
        slip.IssuedByUserId = UserId;
        slip.IssuedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "ÙÛŒØ´ ØµØ§Ø¯Ø± Ø´Ø¯ Ùˆ Ø¯Ø± Ø³ÙˆØ§Ø¨Ù‚ Ø¯Ø§Ø®Ù„ÛŒ Ù¾ÙˆØ±ØªØ§Ù„ Ø«Ø¨Øª Ú¯Ø±Ø¯ÛŒØ¯.";
        return RedirectToPage(new { periodId = slip.PeriodId, slipId = slip.Id });
    }

    private IActionResult Fail(string message, int? periodId = null, int? slipId = null)
    {
        TempData["PayrollManageError"] = message;
        return RedirectToPage(new { periodId, slipId });
    }

    public string PersianPeriod(int year, int month) => $"{year:0000}/{month:00}";
    public string Money(decimal amount) => amount.ToString("N0", CultureInfo.GetCultureInfo("fa-IR"));
    public string StatusLabel(string status) => status switch
    {
        "Open" => "Ø¨Ø§Ø²", "Draft" => "Ù¾ÛŒØ´â€ŒÙ†ÙˆÛŒØ³", "Approved" => "ØªØ£ÛŒÛŒØ¯Ø´Ø¯Ù‡",
        "Issued" => "ØµØ§Ø¯Ø±Ø´Ø¯Ù‡", _ => status
    };
    public string KindLabel(string kind) => kind switch
    {
        "Benefit" => "Ù…Ø²Ø§ÛŒØ§", "Deduction" => "Ú©Ø³ÙˆØ±Ø§Øª", "EmployerCost" => "Ù‡Ø²ÛŒÙ†Ù‡ Ú©Ø§Ø±ÙØ±Ù…Ø§", _ => kind
    };
}


[executed on device: Portal (0e727ccb-1e0f-41e8-ab49-c729c80f35d0)]