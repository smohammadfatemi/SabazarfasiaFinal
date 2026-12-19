using System.Globalization;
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
    public bool IsPrintMode => Request.Query["print"].ToString() is "group" or "single";
    public bool IsSinglePrint => Request.Query["print"].ToString() == "single";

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
            return Fail("سال و ماه شمسی معتبر وارد کنید.");
        var exists = await db.PayrollPeriods.AnyAsync(x => x.PersianYear == PersianYear && x.PersianMonth == PersianMonth, ct);
        if (exists) return Fail("این دوره حقوق قبلاً ایجاد شده است.");
        var pc = new PersianCalendar();
        var period = new PortalPayrollPeriod
        {
            PersianYear = PersianYear, PersianMonth = PersianMonth,
            PayDate = pc.ToDateTime(PersianYear, PersianMonth, 1, 0, 0, 0, 0),
            Status = "Open", CreatedByUserId = UserId
        };
        db.PayrollPeriods.Add(period);
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "دوره حقوق با موفقیت ایجاد شد.";
        return RedirectToPage(new { periodId = period.Id });
    }

    public async Task<IActionResult> OnPostCreateSlipAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId) return Forbid();
        if (BaseAmount < 0 || BenefitsTotal < 0 || DeductionsTotal < 0 || EmployerCostTotal < 0 ||
            TaxAmount < 0 || EmployeeInsuranceAmount < 0 || EmployerInsuranceAmount < 0 || NetPay < 0)
            return Fail("مبالغ فیش نمی‌توانند منفی باشند.");
        var period = await db.PayrollPeriods.SingleOrDefaultAsync(x => x.Id == PeriodId, ct);
        if (period is null) return NotFound();
        if (period.Status != "Open") return Fail("دوره بسته شده و امکان ثبت فیش جدید در آن وجود ندارد.");
        var person = await db.Personnel.SingleOrDefaultAsync(x => x.Id == PersonnelId &&
            x.EmploymentStatus == PersonnelEmploymentStatus.Active && x.EmploymentStatusConfirmed, ct);
        if (person is null) return Fail("یک کارمند فعال و تأییدشده انتخاب کنید.");
        if (await db.PayrollSlips.AnyAsync(x => x.PeriodId == PeriodId && x.PersonnelId == PersonnelId, ct))
            return Fail("برای این کارمند در این دوره قبلاً فیش ثبت شده است.");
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
        TempData["PayrollManageMessage"] = "پیش‌نویس فیش ایجاد شد؛ برای تأیید، ریز اقلام باید با جمع‌های سرآیند تطبیق داده شوند.";
        return RedirectToPage(new { periodId = PeriodId });
    }

    public async Task<IActionResult> OnPostAddLineAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        var slip = await db.PayrollSlips.SingleOrDefaultAsync(x => x.Id == SlipId, ct);
        if (slip is null) return NotFound();
        if (slip.Status != "Draft") return Fail("پس از تأیید، اقلام فیش قابل تغییر نیستند.");
        LineTitle = (LineTitle ?? "").Trim();
        if (LineTitle.Length is < 2 or > 160 || LineAmount <= 0 ||
            LineKind is not ("Benefit" or "Deduction" or "EmployerCost"))
            return Fail("شرح، نوع و مبلغ ردیف را به‌درستی وارد کنید.", slip.PeriodId, slip.Id);
        db.PayrollSlipLines.Add(new PortalPayrollSlipLine
        {
            CompanyId = slip.CompanyId, SlipId = slip.Id, Title = LineTitle,
            Kind = LineKind, Amount = LineAmount, CreatedByUserId = UserId
        });
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "ردیف فیش با موفقیت ثبت شد.";
        return RedirectToPage(new { periodId = slip.PeriodId, slipId = slip.Id });
    }

    public async Task<IActionResult> OnPostApproveAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        var slip = await db.PayrollSlips.SingleOrDefaultAsync(x => x.Id == SlipId, ct);
        if (slip is null) return NotFound();
        if (slip.Status != "Draft") return Fail("وضعیت این فیش اجازه تأیید نمی‌دهد.", slip.PeriodId, slip.Id);
        var lines = await db.PayrollSlipLines.Where(x => x.SlipId == slip.Id).ToListAsync(ct);
        var benefits = lines.Where(x => x.Kind == "Benefit").Sum(x => x.Amount);
        var deductions = lines.Where(x => x.Kind == "Deduction").Sum(x => x.Amount);
        var employer = lines.Where(x => x.Kind == "EmployerCost").Sum(x => x.Amount);
        if (benefits != slip.BenefitsTotal || deductions != slip.DeductionsTotal || employer != slip.EmployerCostTotal)
            return Fail("تأیید انجام نشد: جمع ریز مزایا، کسورات و هزینه کارفرما باید دقیقاً با سرآیند فیش برابر باشد.", slip.PeriodId, slip.Id);
        slip.Status = "Approved";
        slip.ApprovedByUserId = UserId;
        slip.ApprovedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "فیش با موفقیت تأیید شد.";
        return RedirectToPage(new { periodId = slip.PeriodId, slipId = slip.Id });
    }

    public async Task<IActionResult> OnPostIssueAsync(CancellationToken ct)
    {
        if (!await HasHrAccessAsync(ct)) return Forbid();
        var slip = await db.PayrollSlips.SingleOrDefaultAsync(x => x.Id == SlipId, ct);
        if (slip is null) return NotFound();
        if (slip.Status != "Approved") return Fail("فقط فیش تأییدشده قابل صدور است.", slip.PeriodId, slip.Id);
        slip.Status = "Issued";
        slip.IssuedByUserId = UserId;
        slip.IssuedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        TempData["PayrollManageMessage"] = "فیش صادر شد و در سوابق داخلی پورتال ثبت گردید.";
        return RedirectToPage(new { periodId = slip.PeriodId, slipId = slip.Id });
    }

    private IActionResult Fail(string message, int? periodId = null, int? slipId = null)
    {
        TempData["PayrollManageError"] = message;
        return RedirectToPage(new { periodId, slipId });
    }

    public string PersianPeriod(int year, int month)
    {
        string[] months = ["فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور", "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند"];
        return month is >= 1 and <= 12 ? $"{ToPersianDigits(year.ToString("0000", CultureInfo.InvariantCulture))} · {months[month - 1]}" : ToPersianDigits(year.ToString(CultureInfo.InvariantCulture));
    }
    public string ToPersianDigits(string value) => value.Replace("0", "۰").Replace("1", "۱").Replace("2", "۲").Replace("3", "۳").Replace("4", "۴").Replace("5", "۵").Replace("6", "۶").Replace("7", "۷").Replace("8", "۸").Replace("9", "۹");
    public string Money(decimal amount) => amount.ToString("N0", CultureInfo.GetCultureInfo("fa-IR"));
    public string StatusLabel(string status) => status switch
    {
        "Open" => "باز", "Draft" => "پیش‌نویس", "Approved" => "تأییدشده",
        "Issued" => "صادرشده", "Closed" => "بسته", _ => status
    };
    public string KindLabel(string kind) => kind switch
    {
        "Benefit" => "مزایا", "Deduction" => "کسورات", "EmployerCost" => "هزینه کارفرما", _ => kind
    };
}

