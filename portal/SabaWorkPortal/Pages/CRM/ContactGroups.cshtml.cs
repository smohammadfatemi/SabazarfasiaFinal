using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class ContactGroupsModel(PortalDbContext db) : PageModel
{
    public sealed record MemberRow(int ContactId, string ContactName, string CustomerName);
    public sealed record GroupRow(int Id, string Name, string Description, bool IsActive, IReadOnlyList<MemberRow> Members)
    { public int MemberCount => Members.Count; }
    public sealed record ContactOption(int Id, string CustomerName, string FullName);
    public IReadOnlyList<GroupRow> Groups { get; private set; } = [];
    public IReadOnlyList<ContactOption> Contacts { get; private set; } = [];
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string Description { get; set; } = "";
    [BindProperty] public bool IsActive { get; set; } = true;
    [BindProperty] public int ContactGroupId { get; set; }
    [BindProperty] public int ContactId { get; set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public bool SchemaReady { get; private set; }
    private async Task<bool> HasContactSchemaAsync() => await db.Database.SqlQueryRaw<int>(
        "SELECT CASE WHEN OBJECT_ID(N'dbo.CrmContacts', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CrmContactGroups', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CrmContactGroupMembers', N'U') IS NOT NULL THEN 1 ELSE 0 END AS [Value]").SingleAsync() == 1;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(int? editId = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        SchemaReady = await HasContactSchemaAsync();
        if (!SchemaReady) { Notice = "ساختار پایگاه داده گروه‌های مخاطبان هنوز فعال نشده است؛ پس از تأیید و اجرای Migration این بخش در دسترس خواهد بود."; return Page(); }
        var groups = await db.CrmContactGroups.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var memberRows = await (from membership in db.CrmContactGroupMembers.AsNoTracking()
                                join contact in db.CrmContacts.AsNoTracking() on membership.ContactId equals contact.Id
                                join customer in db.CrmCustomers.AsNoTracking() on contact.CustomerId equals customer.Id
                                select new { membership.ContactGroupId, Contact = new MemberRow(contact.Id, contact.FullName, customer.Name) })
            .ToListAsync();
        Groups = groups.Select(x => new GroupRow(x.Id, x.Name, x.Description, x.IsActive,
            memberRows.Where(m => m.ContactGroupId == x.Id).Select(m => m.Contact).OrderBy(m => m.CustomerName).ThenBy(m => m.ContactName).ToList())).ToList();
        Contacts = await (from contact in db.CrmContacts.AsNoTracking()
                          join customer in db.CrmCustomers.AsNoTracking() on contact.CustomerId equals customer.Id
                          where contact.IsActive
                          orderby customer.Name, contact.FullName
                          select new ContactOption(contact.Id, customer.Name, contact.FullName))
            .Take(2000).ToListAsync();
        if (editId is > 0)
        {
            var item = await db.CrmContactGroups.AsNoTracking().SingleOrDefaultAsync(x => x.Id == editId.Value);
            if (item is not null) { EditId = item.Id; Name = item.Name; Description = item.Description; IsActive = item.IsActive; }
        }
        ContactGroupId = Groups.FirstOrDefault()?.Id ?? 0;
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);
        Name = (Name ?? "").Trim(); Description = (Description ?? "").Trim();
        if (Name.Length is < 2 or > 120 || Description.Length > 500)
        { Error = "نام گروه باید بین ۲ تا ۱۲۰ نویسه و توضیحات حداکثر ۵۰۰ نویسه باشد."; await OnGetAsync(EditId); return Page(); }
        var now = DateTime.UtcNow;
        if (EditId is > 0)
        {
            var item = await db.CrmContactGroups.SingleOrDefaultAsync(x => x.Id == EditId.Value);
            if (item is null) return NotFound();
            item.Name = Name; item.Description = Description; item.IsActive = IsActive; item.UpdatedAtUtc = now;
        }
        else
        {
            db.CrmContactGroups.Add(new CrmContactGroup
            {
                CompanyId = db.CurrentCompanyId.Value, Name = Name, Description = Description,
                IsActive = IsActive, CreatedByUserId = UserId, CreatedAtUtc = now, UpdatedAtUtc = now
            });
        }
        try { await db.SaveChangesAsync(); }
        catch (DbUpdateException) { Error = "گروهی با این نام وجود دارد یا ذخیره اطلاعات با خطا روبه‌رو شد."; await OnGetAsync(EditId); return Page(); }
        TempData["Notice"] = "گروه مخاطبان ذخیره شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddMemberAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);
        if (ContactGroupId <= 0 || ContactId <= 0) return BadRequest();
        var group = await db.CrmContactGroups.SingleOrDefaultAsync(x => x.Id == ContactGroupId);
        if (group is null || !await db.CrmContacts.AnyAsync(x => x.Id == ContactId)) return NotFound();
        if (!group.IsActive)
        {
            Error = "به گروه غیرفعال نمی‌توان مخاطب افزود.";
            await OnGetAsync(EditId);
            return Page();
        }
        if (!await db.CrmContactGroupMembers.AnyAsync(x => x.ContactGroupId == ContactGroupId && x.ContactId == ContactId))
        {
            db.CrmContactGroupMembers.Add(new CrmContactGroupMember
            {
                CompanyId = db.CurrentCompanyId.Value, ContactGroupId = ContactGroupId,
                ContactId = ContactId, AddedByUserId = UserId, AddedAtUtc = DateTime.UtcNow
            });
            await db.SaveChangesAsync();
        }
        TempData["Notice"] = "مخاطب به گروه اضافه شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveMemberAsync(int groupId, int contactId)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);
        var item = await db.CrmContactGroupMembers.SingleOrDefaultAsync(x =>
            x.ContactGroupId == groupId && x.ContactId == contactId);
        if (item is null) return NotFound();
        db.CrmContactGroupMembers.Remove(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "مخاطب از گروه خارج شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);
        var item = await db.CrmContactGroups.SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        db.CrmContactGroups.Remove(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "گروه مخاطبان حذف شد.";
        return RedirectToPage();
    }
}
