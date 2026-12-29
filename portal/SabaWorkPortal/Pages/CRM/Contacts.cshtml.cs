using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class ContactsModel(PortalDbContext db) : PageModel
{
    public sealed record CustomerOption(int Id, string Name);
    public sealed record ContactRow(int Id, int CustomerId, string CustomerName, string FullName,
        string JobTitle, string Department, string Phone, string Mobile, string Email, bool IsPrimary, bool IsActive);

    public IReadOnlyList<ContactRow> Contacts { get; private set; } = [];
    public IReadOnlyList<CustomerOption> Customers { get; private set; } = [];
    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public int CustomerId { get; set; }
    [BindProperty] public string FullName { get; set; } = "";
    [BindProperty] public string JobTitle { get; set; } = "";
    [BindProperty] public string Department { get; set; } = "";
    [BindProperty] public string Phone { get; set; } = "";
    [BindProperty] public string Mobile { get; set; } = "";
    [BindProperty] public string Email { get; set; } = "";
    [BindProperty] public bool IsPrimary { get; set; }
    [BindProperty] public bool IsActive { get; set; } = true;
    [BindProperty] public string Notes { get; set; } = "";
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public bool SchemaReady { get; private set; }
    private async Task<bool> HasContactSchemaAsync() => await db.Database.SqlQueryRaw<int>(
        "SELECT CASE WHEN OBJECT_ID(N'dbo.CrmContacts', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CrmContactGroups', N'U') IS NOT NULL AND OBJECT_ID(N'dbo.CrmContactGroupMembers', N'U') IS NOT NULL THEN 1 ELSE 0 END AS [Value]").SingleAsync() == 1;
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(int? editId = null, string? q = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        SchemaReady = await HasContactSchemaAsync();
        if (!SchemaReady) { Notice = "ساختار پایگاه داده اشخاص تماس هنوز فعال نشده است؛ پس از تأیید و اجرای Migration این بخش در دسترس خواهد بود."; return Page(); }
        Customers = await db.CrmCustomers.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new CustomerOption(x.Id, x.Name)).ToListAsync();
        var query = from contact in db.CrmContacts.AsNoTracking()
                    join customer in db.CrmCustomers.AsNoTracking() on contact.CustomerId equals customer.Id
                    select new ContactRow(contact.Id, contact.CustomerId, customer.Name, contact.FullName,
                        contact.JobTitle, contact.Department, contact.Phone, contact.Mobile, contact.Email,
                        contact.IsPrimary, contact.IsActive);
        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            query = query.Where(x => x.FullName.Contains(term) || x.CustomerName.Contains(term)
                || x.Mobile.Contains(term) || x.Phone.Contains(term) || x.Email.Contains(term));
        }
        Contacts = await query.OrderBy(x => x.CustomerName).ThenBy(x => x.FullName).Take(1000).ToListAsync();
        if (editId is > 0)
        {
            var item = await db.CrmContacts.AsNoTracking().SingleOrDefaultAsync(x => x.Id == editId.Value);
            if (item is not null)
            {
                EditId = item.Id; CustomerId = item.CustomerId; FullName = item.FullName;
                JobTitle = item.JobTitle; Department = item.Department; Phone = item.Phone;
                Mobile = item.Mobile; Email = item.Email; IsPrimary = item.IsPrimary;
                IsActive = item.IsActive; Notes = item.Notes;
            }
        }
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);
        FullName = (FullName ?? "").Trim(); JobTitle = (JobTitle ?? "").Trim();
        Department = (Department ?? "").Trim(); Phone = (Phone ?? "").Trim();
        Mobile = (Mobile ?? "").Trim(); Email = (Email ?? "").Trim(); Notes = (Notes ?? "").Trim();
        if (CustomerId <= 0 || FullName.Length is < 2 or > 160 || JobTitle.Length > 120 ||
            Department.Length > 120 || Phone.Length > 40 || Mobile.Length > 40 ||
            Email.Length > 254 || Notes.Length > 2000 ||
            (Email.Length > 0 && !System.Net.Mail.MailAddress.TryCreate(Email, out _)))
        {
            Error = "اطلاعات واردشده معتبر نیست یا از طول مجاز بیشتر است.";
            await OnGetAsync(EditId); return Page();
        }
        if (!await db.CrmCustomers.AnyAsync(x => x.Id == CustomerId)) return NotFound();
        var now = DateTime.UtcNow;
        CrmContact item;
        if (EditId is > 0)
        {
            item = await db.CrmContacts.SingleOrDefaultAsync(x => x.Id == EditId.Value) ?? throw new InvalidOperationException("Contact not found.");
        }
        else
        {
            item = new CrmContact { CompanyId = db.CurrentCompanyId.Value, CreatedAtUtc = now };
            db.CrmContacts.Add(item);
        }
        item.CustomerId = CustomerId; item.FullName = FullName; item.JobTitle = JobTitle;
        item.Department = Department; item.Phone = Phone; item.Mobile = Mobile;
        item.Email = Email; item.IsPrimary = IsPrimary; item.IsActive = IsActive;
        item.Notes = Notes; item.UpdatedAtUtc = now;
        if (IsPrimary)
        {
            var others = await db.CrmContacts.Where(x => x.CustomerId == CustomerId && x.Id != item.Id && x.IsPrimary).ToListAsync();
            foreach (var other in others) other.IsPrimary = false;
        }
        await db.SaveChangesAsync();
        TempData["Notice"] = "اطلاعات شخص تماس ذخیره شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(int id)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);
        var item = await db.CrmContacts.SingleOrDefaultAsync(x => x.Id == id);
        if (item is null) return NotFound();
        db.CrmContacts.Remove(item);
        await db.SaveChangesAsync();
        TempData["Notice"] = "شخص تماس حذف شد.";
        return RedirectToPage();
    }
}
