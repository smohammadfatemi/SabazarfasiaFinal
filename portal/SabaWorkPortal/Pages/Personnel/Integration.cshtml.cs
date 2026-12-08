using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class IntegrationModel(
    PortalDbContext db,
    IConfiguration configuration,
    TadbirPersonnelReadService tadbirReader) : PageModel
{
    public bool IsConfigured { get; private set; }
    public bool HasDedicatedReadOnlyLogin { get; private set; }
    public bool ConnectionTested { get; private set; }
    public int LocalPersonnelCount { get; private set; }
    public int TadbirActiveCount { get; private set; }
    public int TadbirInactiveCount { get; private set; }
    public IReadOnlyList<TadbirPersonnelItem> TadbirPeople { get; private set; } = [];
    public string SourceDatabase { get; private set; } = "SABACOLL";
    public string Status { get; private set; } = "اتصال هنوز پیکربندی نشده است.";

    public async Task OnGetAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var companyId = db.CurrentCompanyId;
        if (companyId is null || (!User.IsInRole("SuperAdmin") &&
            !await db.CompanyMemberships.IgnoreQueryFilters().AnyAsync(x =>
                x.UserId == userId && x.CompanyId == companyId && x.IsActive &&
                (x.Role == "CompanyAdmin" || x.Role == "HRManager"))))
        {
            Response.StatusCode = StatusCodes.Status403Forbidden;
            return;
        }

        IsConfigured = tadbirReader.IsConfigured;
        HasDedicatedReadOnlyLogin = configuration.GetValue<bool>("TadbirPersonnel:ReadOnlyAccountConfirmed");
        LocalPersonnelCount = await db.Personnel.CountAsync();

        if (!IsConfigured || !HasDedicatedReadOnlyLogin)
        {
            Status = "اتصال امن فعال نشده است. ابتدا باید حساب اختصاصی SQL با دسترسی محدود و فقط‌خواندنی ایجاد و تأیید شود.";
            return;
        }

        try
        {
            TadbirPeople = await tadbirReader.GetPeopleAsync(HttpContext.RequestAborted);
            TadbirActiveCount = TadbirPeople.Count(x => x.IsActive);
            TadbirInactiveCount = TadbirPeople.Count - TadbirActiveCount;
            ConnectionTested = true;
            Status = "اتصال فقط‌خواندنی برقرار شد؛ اطلاعات زیر مستقیماً از تدبیر خوانده شده‌اند.";
        }
        catch
        {
            Status = "اتصال برقرار نشد یا سطح دسترسی حساب SQL با سیاست فقط‌خواندنی مطابقت ندارد. جزئیات فنی در گزارش امن سرور بررسی شود.";
        }
    }
}