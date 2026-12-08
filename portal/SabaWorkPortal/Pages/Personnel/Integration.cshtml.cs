using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class IntegrationModel(PortalDbContext db, IConfiguration configuration) : PageModel
{
    public bool IsConfigured { get; private set; }
    public bool HasDedicatedReadOnlyLogin { get; private set; }
    public int LocalPersonnelCount { get; private set; }
    public string SourceDatabase { get; private set; } = "SABACOLL";
    public string Status { get; private set; } = "اتصال هنوز پیکربندی نشده است.";

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (companyId is null || (!User.IsInRole("SuperAdmin") &&
            !await db.CompanyMemberships.IgnoreQueryFilters().AnyAsync(x => x.UserId == userId && x.CompanyId == companyId && x.IsActive && (x.Role == "CompanyAdmin" || x.Role == "HRManager"))))
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        IsConfigured = !string.IsNullOrWhiteSpace(configuration.GetConnectionString("TadbirPersonnel"));
        HasDedicatedReadOnlyLogin = configuration.GetValue<bool>("TadbirPersonnel:ReadOnlyAccountConfirmed");
        LocalPersonnelCount = await db.Personnel.CountAsync();
        Status = IsConfigured && HasDedicatedReadOnlyLogin
            ? "تنظیم اتصال ثبت شده؛ پیش از فعال‌سازی باید آزمون مجوز فقط‌خواندنی انجام شود."
            : "اتصال امن هنوز آماده نیست. به حساب SQL اختصاصی فقط‌خواندنی نیاز است؛ حساب مدیر SQL برای پورتال مجاز نیست.";
    }
}