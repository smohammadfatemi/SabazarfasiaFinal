using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Equipment;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public sealed record EquipmentRow(int Id, string AssetTag, string Title, string Category, string SerialNumber, string Location, string Condition, string Status, string? AssignedUserId, string AssignedName);
    public IReadOnlyList<EquipmentRow> Items { get; private set; } = [];
    public IReadOnlyList<PortalUser> Employees { get; private set; } = [];
    public int TotalCount { get; private set; }
    public int AssignedCount { get; private set; }
    public int InStockCount { get; private set; }
    public int MaintenanceCount { get; private set; }
    public bool CanManage { get; private set; }
    [BindProperty] public string AssetTag { get; set; } = "";
    [BindProperty] public string Title { get; set; } = "";
    [BindProperty] public string Category { get; set; } = "";
    [BindProperty] public string Manufacturer { get; set; } = "";
    [BindProperty] public string Model { get; set; } = "";
    [BindProperty] public string SerialNumber { get; set; } = "";
    [BindProperty] public string Location { get; set; } = "";
    [BindProperty] public string Condition { get; set; } = "سالم";
    [BindProperty] public DateTime? PurchasedAt { get; set; }
    [BindProperty] public decimal? PurchasePrice { get; set; }
    [BindProperty] public string? Notes { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (db.CurrentCompanyId is null) return Forbid();
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await EnsureManagerAsync()) return Forbid();
        AssetTag = (AssetTag ?? "").Trim();
        Title = (Title ?? "").Trim();
        Category = (Category ?? "").Trim();
        if (AssetTag.Length is < 2 or > 40) ModelState.AddModelError(nameof(AssetTag), "شماره پلاک باید بین ۲ تا ۴۰ نویسه باشد.");
        if (Title.Length is < 2 or > 160) ModelState.AddModelError(nameof(Title), "عنوان تجهیز معتبر نیست.");
        if (Category.Length is < 2 or > 80) ModelState.AddModelError(nameof(Category), "دسته‌بندی تجهیز را وارد کنید.");
        if (PurchasePrice < 0) ModelState.AddModelError(nameof(PurchasePrice), "مبلغ خرید نمی‌تواند منفی باشد.");
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }
        var companyId = db.CurrentCompanyId!.Value;
        if (await db.UserEquipment.AnyAsync(x => x.AssetTag == AssetTag))
        {
            ModelState.AddModelError(nameof(AssetTag), "این شماره پلاک در شرکت جاری قبلاً ثبت شده است.");
            await LoadAsync(); return Page();
        }
        var item = new UserEquipment
        {
            CompanyId = companyId, AssetTag = AssetTag, Title = Title, Category = Category,
            Manufacturer = (Manufacturer ?? "").Trim(), Model = (Model ?? "").Trim(),
            SerialNumber = (SerialNumber ?? "").Trim(), Location = (Location ?? "").Trim(),
            Condition = Condition, Status = "موجود در انبار", PurchasedAt = PurchasedAt,
            PurchasePrice = PurchasePrice, Notes = string.IsNullOrWhiteSpace(Notes) ? null : Notes.Trim(),
            CreatedByUserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, CreatedAtUtc = DateTime.UtcNow
        };
        db.UserEquipment.Add(item);
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = companyId, UserId = item.CreatedByUserId, ActionKey = "equipment.created", EntityType = "UserEquipment", Description = $"تجهیز با پلاک {AssetTag} ثبت شد." });
        await db.SaveChangesAsync();
        TempData["Success"] = "تجهیز با موفقیت در دفتر اموال ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAssignAsync(int equipmentId, string userId)
    {
        if (!await EnsureManagerAsync()) return Forbid();
        if (string.IsNullOrWhiteSpace(userId)) return BadRequest();
        var item = await db.UserEquipment.SingleOrDefaultAsync(x => x.Id == equipmentId);
        if (item is null) return NotFound();
        var membership = await db.CompanyMemberships.AsNoTracking().AnyAsync(x => x.UserId == userId && x.IsActive);
        if (!membership) { TempData["Error"] = "کاربر در شرکت فعال عضویت ندارد."; return RedirectToPage(); }
        var user = await db.Users.AsNoTracking().Where(x => x.Id == userId).Select(x => x.DisplayName).SingleOrDefaultAsync();
        if (user is null) return NotFound();
        item.AssignedUserId = userId; item.AssignedAtUtc = DateTime.UtcNow; item.ReturnedAtUtc = null; item.Status = "تحویل‌شده";
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = item.CompanyId, UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, ActionKey = "equipment.assigned", EntityType = "UserEquipment", EntityId = item.Id.ToString(), Description = $"پلاک {item.AssetTag} به {user} تحویل شد." });
        await db.SaveChangesAsync();
        TempData["Success"] = "تحویل تجهیز و مسئولیت کاربر ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostReturnAsync(int equipmentId)
    {
        if (!await EnsureManagerAsync()) return Forbid();
        var item = await db.UserEquipment.SingleOrDefaultAsync(x => x.Id == equipmentId);
        if (item is null) return NotFound();
        if (item.AssignedUserId is null) { TempData["Error"] = "این تجهیز در حال حاضر به کاربری تحویل نشده است."; return RedirectToPage(); }
        item.AssignedUserId = null; item.ReturnedAtUtc = DateTime.UtcNow; item.Status = "موجود در انبار";
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = item.CompanyId, UserId = User.FindFirstValue(ClaimTypes.NameIdentifier)!, ActionKey = "equipment.returned", EntityType = "UserEquipment", EntityId = item.Id.ToString(), Description = $"تجهیز با پلاک {item.AssetTag} عودت داده شد." });
        await db.SaveChangesAsync();
        TempData["Success"] = "عودت تجهیز ثبت شد.";
        return RedirectToPage();
    }

    private async Task<bool> EnsureManagerAsync()
    {
        var companyId = db.CurrentCompanyId;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(userId)) return false;
        var role = await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive).Select(x => x.Role).SingleOrDefaultAsync();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        return CanManage;
    }

    private async Task LoadAsync()
    {
        var companyId = db.CurrentCompanyId!.Value;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var role = await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive).Select(x => x.Role).SingleOrDefaultAsync();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "Technician";
        var query = db.UserEquipment.AsNoTracking();
        if (!CanManage) query = query.Where(x => x.AssignedUserId == userId);
        Items = await (from x in query
                       join u in db.Users.AsNoTracking() on x.AssignedUserId equals u.Id into users
                       from u in users.DefaultIfEmpty()
                       orderby x.AssetTag
                       select new EquipmentRow(x.Id, x.AssetTag, x.Title, x.Category, x.SerialNumber, x.Location, x.Condition, x.Status, x.AssignedUserId, u == null ? "—" : u.DisplayName))
                       .ToListAsync();
        TotalCount = await db.UserEquipment.CountAsync();
        AssignedCount = await db.UserEquipment.CountAsync(x => x.AssignedUserId != null);
        InStockCount = await db.UserEquipment.CountAsync(x => x.Status == "موجود در انبار");
        MaintenanceCount = await db.UserEquipment.CountAsync(x => x.Status == "تعمیر");
        if (CanManage)
            Employees = await (from m in db.CompanyMemberships.AsNoTracking()
                               join u in db.Users.AsNoTracking() on m.UserId equals u.Id
                               where m.CompanyId == companyId && m.IsActive
                               orderby u.DisplayName
                               select u).ToListAsync();
    }
}
