using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.Projects;

[Authorize]
public class RoadmapModel(PortalDbContext db) : PageModel
{
    public sealed record Milestone(string Title, string Status, string Detail, string Target, int Progress);
    public IReadOnlyList<Milestone> Milestones { get; private set; } = [];
    public int CompletedCount => Milestones.Count(x => x.Progress == 100);
    public int TotalProgress => Milestones.Count == 0 ? 0 : (int)Math.Round(Milestones.Average(x => x.Progress));

    private async Task<string?> ActiveRoleAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (string.IsNullOrWhiteSpace(userId) || companyId is null) return null;
        return await db.CompanyMemberships.IgnoreQueryFilters().AsNoTracking()
            .Where(m => m.UserId == userId && m.CompanyId == companyId && m.IsActive)
            .Select(m => m.Role).FirstOrDefaultAsync();
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await ActiveRoleAsync();
        if (!User.IsInRole("SuperAdmin") && role != "CompanyAdmin") return Forbid();

        Milestones =
        [
            new("هسته پورتال و زیرساخت", "پیاده‌سازی‌شده؛ نیازمند تأیید پذیرش", "ورود کاربران، نقش‌ها، محدوده شرکت، ثبت فعالیت و ساختار پایگاه داده.", "بازبینی نهایی", 90),
            new("مکاتبات و ارتباطات داخلی", "نیازمند تکمیل یکپارچه‌سازی", "پیام‌رسان، اعلان‌ها و اتصال گردش مکاتبات به CRM و فرایندهای سازمانی.", "مرحله بعد", 55),
            new("CRM و مدیریت مشتریان", "پیاده‌سازی اولیه؛ آزمون CI در جریان", "پرونده مشتری، تاریخچه تعاملات، قیف فروش (سرنخ/فعال/غیرفعال)، تغییر مسئول پیگیری، ثبت تاریخچه، موعدها و گزارش تماس. آزمون نهایی و پذیرش کاربر باقی است.", "تکمیل آزمون و بازبینی امنیت", 88),
            new("اتصال Issabel و VoIP", "ورود CSV آماده؛ اتصال خودکار باقی‌مانده", "پیش‌نمایش و ورود CDR، اتصال تماس به مشتری و بررسی مسیر امن دریافت خودکار اطلاعات.", "پس از تأیید دسترسی PBX", 60),
            new("یکپارچه‌سازی فرایندهای سازمانی", "برنامه‌ریزی‌شده", "اتصال فروش، مکاتبات، درخواست‌ها و سایر گردش‌کارهای موردنیاز شرکت.", "پس از تثبیت CRM", 10),
            new("آزمون جامع، امنیت و بسته نصب", "شروع نشده", "آزمون نقش‌ها و جداسازی داده‌ها، رفع اشکال، مستندات، بسته نصب و اجرای آزمایشی روی سرور.", "مرحله پایانی", 0)
        ];
        return Page();
    }
}