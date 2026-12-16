using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.PhoneDirectory;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    [BindProperty, Required, StringLength(160)]
    public string FullName { get; set; } = "";
    [BindProperty, StringLength(160)]
    public string? Organization { get; set; }
    [BindProperty, StringLength(120)]
    public string? Department { get; set; }
    [BindProperty, StringLength(120)]
    public string? Position { get; set; }
    [BindProperty, StringLength(40)]
    public string? WorkPhone { get; set; }
    [BindProperty, StringLength(40)]
    public string? MobilePhone { get; set; }
    [BindProperty, EmailAddress, StringLength(254)]
    public string? Email { get; set; }
    [BindProperty, StringLength(2000)]
    public string? Notes { get; set; }
    [BindProperty]
    public int? ContactId { get; set; }

    public IReadOnlyList<PersonalDirectoryContact> Contacts { get; private set; } = [];
    public PersonalDirectoryContact? Editing { get; private set; }
    public string SearchTerm { get; private set; } = "";
    public int TotalCount { get; private set; }

    private string? CurrentUserId => User.FindFirstValue(ClaimTypes.NameIdentifier);
    private int? CurrentCompanyId => db.CurrentCompanyId;

    public async Task<IActionResult> OnGetAsync(string? q, int? editId)
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        SearchTerm = (q ?? "").Trim();
        var query = db.PersonalDirectoryContacts.AsNoTracking()
            .Where(x => x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
        if (SearchTerm.Length > 0)
            query = query.Where(x => x.FullName.Contains(SearchTerm)
                || (x.Organization != null && x.Organization.Contains(SearchTerm))
                || (x.Department != null && x.Department.Contains(SearchTerm))
                || (x.Position != null && x.Position.Contains(SearchTerm))
                || (x.WorkPhone != null && x.WorkPhone.Contains(SearchTerm))
                || (x.MobilePhone != null && x.MobilePhone.Contains(SearchTerm))
                || (x.Email != null && x.Email.Contains(SearchTerm)));
        TotalCount = await query.CountAsync();
        Contacts = await query.OrderBy(x => x.FullName).Take(500).ToListAsync();
        if (editId is not null)
        {
            Editing = await db.PersonalDirectoryContacts.AsNoTracking()
                .SingleOrDefaultAsync(x => x.Id == editId && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
            if (Editing is null) return NotFound();
            FullName = Editing.FullName;
            Organization = Editing.Organization;
            Department = Editing.Department;
            Position = Editing.Position;
            WorkPhone = Editing.WorkPhone;
            MobilePhone = Editing.MobilePhone;
            Email = Editing.Email;
            Notes = Editing.Notes;
            ContactId = Editing.Id;
        }
        ViewData["Title"] = "دفتر تلفن من";
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync()
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        if (!ModelState.IsValid)
        {
            await LoadContactsAsync();
            ViewData["Title"] = "دفتر تلفن من";
            return Page();
        }

        PersonalDirectoryContact contact;
        if (ContactId is int id)
        {
            contact = await db.PersonalDirectoryContacts.SingleOrDefaultAsync(x =>
                x.Id == id && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId) ?? null!;
            if (contact is null) return NotFound();
        }
        else
        {
            contact = new PersonalDirectoryContact
            {
                CompanyId = CurrentCompanyId.Value,
                OwnerUserId = CurrentUserId,
                CreatedAtUtc = DateTime.UtcNow
            };
            db.PersonalDirectoryContacts.Add(contact);
        }

        contact.FullName = FullName.Trim();
        contact.Organization = Clean(Organization);
        contact.Department = Clean(Department);
        contact.Position = Clean(Position);
        contact.WorkPhone = Clean(WorkPhone);
        contact.MobilePhone = Clean(MobilePhone);
        contact.Email = Clean(Email)?.ToLowerInvariant();
        contact.Notes = Clean(Notes);
        contact.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["DirectoryMessage"] = ContactId is null ? "مخاطب به دفتر شخصی شما اضافه شد." : "مخاطب به‌روزرسانی شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync()
    {
        if (CurrentCompanyId is null || string.IsNullOrWhiteSpace(CurrentUserId)) return Forbid();
        if (ContactId is not int id) return BadRequest();
        var contact = await db.PersonalDirectoryContacts.SingleOrDefaultAsync(x =>
            x.Id == id && x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId);
        if (contact is null) return NotFound();
        db.PersonalDirectoryContacts.Remove(contact);
        await db.SaveChangesAsync();
        TempData["DirectoryMessage"] = "مخاطب از دفتر شخصی شما حذف شد.";
        return RedirectToPage();
    }

    private async Task LoadContactsAsync()
    {
        Contacts = await db.PersonalDirectoryContacts.AsNoTracking()
            .Where(x => x.CompanyId == CurrentCompanyId && x.OwnerUserId == CurrentUserId)
            .OrderBy(x => x.FullName).Take(500).ToListAsync();
        TotalCount = Contacts.Count;
    }

    private static string? Clean(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}