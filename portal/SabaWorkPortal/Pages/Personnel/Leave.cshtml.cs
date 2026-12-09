using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Personnel;

[Authorize]
public sealed class LeaveModel(PortalDbContext db, TadbirPersonnelReadService tadbir, IConfiguration configuration) : PageModel
{
    public IReadOnlyList<TadbirPersonnelItem> People { get; private set; } = [];
    public IReadOnlyList<TadbirPersonnelLeave> Entries { get; private set; } = [];
    public TadbirPersonnelItem? SelectedPerson { get; private set; }
    public int? SelectedId { get; private set; }
    public string Status { get; private set; } = "اتصال فقط‌خواندنی تدبیر هنوز تأیید نشده است.";
    public bool Connected { get; private set; }

    private async Task<bool> AllowedAsync()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (db.CurrentCompanyId is not int companyId || string.IsNullOrWhiteSpace(userId)) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        return await db.CompanyMemberships.IgnoreQueryFilters().AnyAsync(x =>
            x.CompanyId == companyId && x.UserId == userId && x.IsActive &&
            (x.Role == "CompanyAdmin" || x.Role == "HRManager"));
    }

    public async Task<IActionResult> OnGetAsync(int? id, CancellationToken cancellationToken)
    {
        if (!await AllowedAsync()) return Forbid();
        if (!configuration.GetValue<bool>("TadbirPersonnel:ReadOnlyAccountConfirmed") || !tadbir.IsConfigured)
            return Page();
        try
        {
            People = await tadbir.GetPeopleAsync(cancellationToken);
            Connected = true;
            Status = "سوابق کاردکس مرخصی از تدبیر، فقط برای مشاهده، خوانده می‌شود.";
            if (id.HasValue)
            {
                SelectedPerson = People.FirstOrDefault(x => x.TadbirPersonId == id.Value);
                if (SelectedPerson is null) return NotFound();
                SelectedId = id.Value;
                Entries = await tadbir.GetLeaveAsync(id.Value, cancellationToken);
            }
        }
        catch
        {
            Status = "اتصال امن یا مجوزهای فقط‌خواندنی کامل نیست؛ تنظیمات اتصال را بررسی کنید.";
        }
        return Page();
    }
}