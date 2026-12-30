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
    public sealed record CustomerLinkRow(int CustomerId, string CustomerName, bool IsPrimary);
    public sealed record ContactRow(
        int Id,
        string FullName,
        string JobTitle,
        string Department,
        string Phone,
        string Mobile,
        string Email,
        bool IsPrimary,
        bool IsActive,
        IReadOnlyList<CustomerLinkRow> CustomerLinks);

    public IReadOnlyList<ContactRow> Contacts { get; private set; } = [];
    public IReadOnlyList<CustomerOption> Customers { get; private set; } = [];

    [BindProperty] public int? EditId { get; set; }
    [BindProperty] public int? CustomerId { get; set; }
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

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> HasContactSchemaAsync() =>
        await db.Database.SqlQueryRaw<int>(
            "SELECT CASE WHEN OBJECT_ID(N'dbo.CrmContacts', N'U') IS NOT NULL " +
            "AND OBJECT_ID(N'dbo.CrmContactGroups', N'U') IS NOT NULL " +
            "AND OBJECT_ID(N'dbo.CrmContactGroupMembers', N'U') IS NOT NULL " +
            "AND OBJECT_ID(N'dbo.CrmContactCustomerLinks', N'U') IS NOT NULL " +
            "THEN 1 ELSE 0 END AS [Value]").SingleAsync() == 1;

    public async Task<IActionResult> OnGetAsync(int? editId = null, string? q = null)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();

        SchemaReady = await HasContactSchemaAsync();
        if (!SchemaReady)
        {
            Notice = "ساختار دفترچه اشخاص و ارتباط چندگانه مشتریان هنوز فعال نشده است. پس از تأیید و اجرای مهاجرت پایگاه‌داده، این بخش فعال خواهد شد.";
            return Page();
        }

        Customers = await db.CrmCustomers.AsNoTracking()
            .OrderBy(x => x.Name)
            .Select(x => new CustomerOption(x.Id, x.Name))
            .ToListAsync();

        var contacts = await db.CrmContacts.AsNoTracking()
            .OrderBy(x => x.FullName)
            .Take(1000)
            .ToListAsync();

        var links = await (
            from link in db.CrmContactCustomerLinks.AsNoTracking()
            join customer in db.CrmCustomers.AsNoTracking() on link.CustomerId equals customer.Id
            select new
            {
                link.ContactId,
                link.CustomerId,
                CustomerName = customer.Name,
                link.IsPrimary
            }).ToListAsync();

        var rows = contacts.Select(contact => new ContactRow(
            contact.Id,
            contact.FullName,
            contact.JobTitle,
            contact.Department,
            contact.Phone,
            contact.Mobile,
            contact.Email,
            contact.IsPrimary,
            contact.IsActive,
            links.Where(link => link.ContactId == contact.Id)
                .OrderByDescending(link => link.IsPrimary)
                .ThenBy(link => link.CustomerName)
                .Select(link => new CustomerLinkRow(link.CustomerId, link.CustomerName, link.IsPrimary))
                .ToList())).ToList();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            rows = rows.Where(x =>
                x.FullName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.JobTitle.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Department.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Mobile.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Phone.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.Email.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                x.CustomerLinks.Any(link => link.CustomerName.Contains(term, StringComparison.OrdinalIgnoreCase)))
                .ToList();
        }

        Contacts = rows;

        if (editId is > 0)
        {
            var item = await db.CrmContacts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == editId.Value);
            if (item is not null)
            {
                EditId = item.Id;
                CustomerId = item.CustomerId;
                FullName = item.FullName;
                JobTitle = item.JobTitle;
                Department = item.Department;
                Phone = item.Phone;
                Mobile = item.Mobile;
                Email = item.Email;
                IsPrimary = item.IsPrimary;
                IsActive = item.IsActive;
                Notes = item.Notes;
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

        FullName = (FullName ?? "").Trim();
        JobTitle = (JobTitle ?? "").Trim();
        Department = (Department ?? "").Trim();
        Phone = (Phone ?? "").Trim();
        Mobile = (Mobile ?? "").Trim();
        Email = (Email ?? "").Trim();
        Notes = (Notes ?? "").Trim();

        if (CustomerId is <= 0 || FullName.Length is < 2 or > 160 ||
            JobTitle.Length > 120 || Department.Length > 120 ||
            Phone.Length > 40 || Mobile.Length > 40 ||
            Email.Length > 254 || Notes.Length > 2000 ||
            (Email.Length > 0 && !System.Net.Mail.MailAddress.TryCreate(Email, out _)))
        {
            Error = "اطلاعات واردشده معتبر نیست؛ نام شخص را بررسی کنید و قالب رایانامه را اصلاح کنید.";
            await OnGetAsync(EditId);
            return Page();
        }

        if (CustomerId is int selectedCustomerId &&
            !await db.CrmCustomers.AnyAsync(x => x.Id == selectedCustomerId))
            return NotFound();

        var now = DateTime.UtcNow;
        CrmContact item;
        if (EditId is > 0)
        {
            item = await db.CrmContacts.SingleOrDefaultAsync(x => x.Id == EditId.Value)
                ?? throw new InvalidOperationException("Contact not found.");
        }
        else
        {
            item = new CrmContact
            {
                CompanyId = db.CurrentCompanyId.Value,
                CreatedAtUtc = now
            };
            db.CrmContacts.Add(item);
        }

        item.CustomerId = CustomerId;
        item.FullName = FullName;
        item.JobTitle = JobTitle;
        item.Department = Department;
        item.Phone = Phone;
        item.Mobile = Mobile;
        item.Email = Email;
        item.IsPrimary = IsPrimary && CustomerId.HasValue;
        item.IsActive = IsActive;
        item.Notes = Notes;
        item.UpdatedAtUtc = now;

        await db.SaveChangesAsync();

        var customerLinks = await db.CrmContactCustomerLinks
            .Where(x => x.ContactId == item.Id)
            .ToListAsync();
        foreach (var link in customerLinks) link.IsPrimary = false;

        if (CustomerId is int customerId)
        {
            var selectedLink = customerLinks.SingleOrDefault(x => x.CustomerId == customerId);
            if (selectedLink is null)
            {
                selectedLink = new CrmContactCustomerLink
                {
                    CompanyId = db.CurrentCompanyId.Value,
                    ContactId = item.Id,
                    CustomerId = customerId,
                    CreatedByUserId = UserId,
                    CreatedAtUtc = now
                };
                db.CrmContactCustomerLinks.Add(selectedLink);
            }
            selectedLink.IsPrimary = true;
        }
        await db.SaveChangesAsync();
        TempData["Notice"] = "اطلاعات شخص تماس ذخیره شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddCustomerAsync(int contactId, int customerId)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);

        var contact = await db.CrmContacts.SingleOrDefaultAsync(x => x.Id == contactId);
        if (contact is null) return NotFound();
        if (!await db.CrmCustomers.AnyAsync(x => x.Id == customerId)) return NotFound();

        var link = await db.CrmContactCustomerLinks.SingleOrDefaultAsync(
            x => x.ContactId == contactId && x.CustomerId == customerId);

        if (link is null)
        {
            var hasPrimary = await db.CrmContactCustomerLinks.AnyAsync(
                x => x.ContactId == contactId && x.IsPrimary);
            link = new CrmContactCustomerLink
            {
                CompanyId = db.CurrentCompanyId.Value,
                ContactId = contactId,
                CustomerId = customerId,
                IsPrimary = !hasPrimary,
                CreatedByUserId = UserId,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.CrmContactCustomerLinks.Add(link);

            if (!hasPrimary)
            {
                contact.CustomerId = customerId;
                contact.UpdatedAtUtc = DateTime.UtcNow;
            }

            await db.SaveChangesAsync();
        }
        else if (!link.IsPrimary &&
                 !await db.CrmContactCustomerLinks.AnyAsync(x => x.ContactId == contactId && x.IsPrimary))
        {
            link.IsPrimary = true;
            contact.CustomerId = customerId;
            contact.UpdatedAtUtc = DateTime.UtcNow;
            await db.SaveChangesAsync();
        }

        TempData["Notice"] = "ارتباط شخص با مشتری افزوده شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveCustomerAsync(int contactId, int customerId)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (!await HasContactSchemaAsync()) return StatusCode(503);

        var contact = await db.CrmContacts.SingleOrDefaultAsync(x => x.Id == contactId);
        if (contact is null) return NotFound();

        var link = await db.CrmContactCustomerLinks.SingleOrDefaultAsync(
            x => x.ContactId == contactId && x.CustomerId == customerId);
        if (link is null) return NotFound();

        db.CrmContactCustomerLinks.Remove(link);
        if (contact.CustomerId == customerId)
        {
            var nextPrimary = await db.CrmContactCustomerLinks
                .Where(x => x.ContactId == contactId && x.CustomerId != customerId)
                .OrderByDescending(x => x.IsPrimary)
                .ThenBy(x => x.CreatedAtUtc)
                .FirstOrDefaultAsync();

            if (nextPrimary is null)
            {
                contact.CustomerId = null;
                contact.IsPrimary = false;
            }
            else
            {
                nextPrimary.IsPrimary = true;
                contact.CustomerId = nextPrimary.CustomerId;
                contact.IsPrimary = false;
            }
            contact.UpdatedAtUtc = DateTime.UtcNow;
        }

        await db.SaveChangesAsync();
        TempData["Notice"] = "ارتباط شخص با مشتری حذف شد.";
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
