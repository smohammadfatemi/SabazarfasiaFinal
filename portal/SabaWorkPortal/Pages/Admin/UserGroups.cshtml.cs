using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class UserGroupsModel(PortalDbContext db) : PageModel
{
    public sealed record MemberRow(string UserId, string DisplayName, string Role);
    public sealed record GroupRow(int Id, string Code, string Name, string GroupType, string Description, string? ManagerUserId, string ManagerName, bool IsActive, IReadOnlyList<MemberRow> Members);

    public IReadOnlyList<GroupRow> Groups { get; private set; } = [];
    public IReadOnlyList<MemberRow> Employees { get; private set; } = [];
    public int TotalMembers { get; private set; }
    public int ActiveGroups { get; private set; }

    [BindProperty] public string Code { get; set; } = "";
    [BindProperty] public string Name { get; set; } = "";
    [BindProperty] public string GroupType { get; set; } = "Department";
    [BindProperty] public string? Description { get; set; }
    [BindProperty] public string? ManagerUserId { get; set; }

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        Code = (Code ?? "").Trim().ToUpperInvariant();
        Name = (Name ?? "").Trim();
        Description = (Description ?? "").Trim();
        if (!Regex.IsMatch(Code, "^[A-Z0-9-]{2,40}$")) ModelState.AddModelError(nameof(Code), "کد گروه باید ۲ تا ۴۰ نویسه انگلیسی، عدد یا خط تیره باشد.");
        if (Name.Length is < 2 or > 120) ModelState.AddModelError(nameof(Name), "نام گروه باید بین ۲ تا ۱۲۰ نویسه باشد.");
        if (Description?.Length > 1000) ModelState.AddModelError(nameof(Description), "توضیحات بیش از حد مجاز است.");
        if (GroupType is not ("Department" or "Team" or "Project" or "Functional")) ModelState.AddModelError(nameof(GroupType), "نوع گروه معتبر نیست.");
        var companyId = db.CurrentCompanyId!.Value;
        if (await db.CompanyUserGroups.AnyAsync(x => x.Code == Code))
            ModelState.AddModelError(nameof(Code), "این کد گروه در شرکت جاری قبلاً ثبت شده است.");
        if (!string.IsNullOrWhiteSpace(ManagerUserId) &&
            !await db.CompanyMemberships.AnyAsync(x => x.CompanyId == companyId && x.UserId == ManagerUserId && x.IsActive))
            ModelState.AddModelError(nameof(ManagerUserId), "مدیر انتخاب‌شده عضو فعال شرکت نیست.");
        if (!ModelState.IsValid) { await LoadAsync(); return Page(); }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var group = new CompanyUserGroup
        {
            CompanyId = companyId, Code = Code, Name = Name, GroupType = GroupType,
            Description = Description ?? "", ManagerUserId = ManagerUserId,
            CreatedByUserId = userId, CreatedAtUtc = DateTime.UtcNow, IsActive = true
        };
        db.CompanyUserGroups.Add(group);
        if (!string.IsNullOrWhiteSpace(ManagerUserId))
            db.CompanyUserGroupMembers.Add(new CompanyUserGroupMember
            {
                CompanyId = companyId, Group = group, UserId = ManagerUserId,
                AssignedByUserId = userId, AssignedAtUtc = DateTime.UtcNow
            });
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId, UserId = userId, ActionKey = "user-group.created",
            EntityType = "CompanyUserGroup", Description = $"گروه {Name} با کد {Code} ایجاد شد."
        });
        await db.SaveChangesAsync();
        TempData["Success"] = "گروه سازمانی ایجاد شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostAddMemberAsync(int groupId, string userId)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        var group = await db.CompanyUserGroups.SingleOrDefaultAsync(x => x.Id == groupId);
        if (group is null) return NotFound();
        var member = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.UserId == userId && x.IsActive)
            .Select(x => x.UserId).SingleOrDefaultAsync();
        if (member is null) { TempData["Error"] = "کاربر انتخاب‌شده عضو فعال شرکت نیست."; return RedirectToPage(); }
        if (await db.CompanyUserGroupMembers.AnyAsync(x => x.GroupId == groupId && x.UserId == userId))
        { TempData["Error"] = "این کاربر از قبل عضو گروه است."; return RedirectToPage(); }
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        db.CompanyUserGroupMembers.Add(new CompanyUserGroupMember
        {
            CompanyId = companyId, GroupId = groupId, UserId = userId,
            AssignedAtUtc = DateTime.UtcNow, AssignedByUserId = actor
        });
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = companyId, UserId = actor, ActionKey = "user-group.member-added", EntityType = "CompanyUserGroup", EntityId = groupId.ToString(), Description = $"کاربر {userId} به گروه {group.Name} افزوده شد." });
        await db.SaveChangesAsync();
        TempData["Success"] = "عضویت کاربر در گروه ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRemoveMemberAsync(int groupId, string userId)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId!.Value;
        var group = await db.CompanyUserGroups.SingleOrDefaultAsync(x => x.Id == groupId);
        if (group is null) return NotFound();
        var member = await db.CompanyUserGroupMembers.SingleOrDefaultAsync(x => x.GroupId == groupId && x.UserId == userId);
        if (member is null) return NotFound();
        if (group.ManagerUserId == userId) group.ManagerUserId = null;
        db.CompanyUserGroupMembers.Remove(member);
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = companyId, UserId = actor, ActionKey = "user-group.member-removed", EntityType = "CompanyUserGroup", EntityId = groupId.ToString(), Description = $"کاربر {userId} از گروه {group.Name} حذف شد." });
        await db.SaveChangesAsync();
        TempData["Success"] = "عضویت کاربر از گروه برداشته شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int groupId)
    {
        if (!await CanManageAsync()) return Forbid();
        var group = await db.CompanyUserGroups.SingleOrDefaultAsync(x => x.Id == groupId);
        if (group is null) return NotFound();
        group.IsActive = !group.IsActive;
        var actor = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        db.ActivityLogs.Add(new PortalActivityLog { CompanyId = group.CompanyId, UserId = actor, ActionKey = "user-group.status-changed", EntityType = "CompanyUserGroup", EntityId = groupId.ToString(), Description = $"وضعیت گروه {group.Name} تغییر کرد." });
        await db.SaveChangesAsync();
        TempData["Success"] = group.IsActive ? "گروه فعال شد." : "گروه غیرفعال شد.";
        return RedirectToPage();
    }

    private async Task<bool> CanManageAsync()
    {
        if (db.CurrentCompanyId is null) return false;
        if (User.IsInRole("SuperAdmin")) return true;
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return !string.IsNullOrWhiteSpace(userId) &&
            await db.CompanyMemberships.AsNoTracking().AnyAsync(x =>
                x.CompanyId == db.CurrentCompanyId && x.UserId == userId && x.IsActive && x.Role == "CompanyAdmin");
    }

    private async Task LoadAsync()
    {
        var companyId = db.CurrentCompanyId!.Value;
        Employees = await (from m in db.CompanyMemberships.AsNoTracking()
                           join u in db.Users.AsNoTracking() on m.UserId equals u.Id
                           where m.CompanyId == companyId && m.IsActive
                           orderby u.DisplayName
                           select new MemberRow(u.Id, u.DisplayName, m.Role)).ToListAsync();
        var groups = await db.CompanyUserGroups.AsNoTracking().OrderBy(x => x.Name).ToListAsync();
        var managerIds = groups.Where(x => x.ManagerUserId != null).Select(x => x.ManagerUserId!).Distinct().ToList();
        var names = await db.Users.AsNoTracking().Where(x => managerIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName);
        var rows = new List<GroupRow>();
        foreach (var groupItem in groups)
        {
            var members = await (from gm in db.CompanyUserGroupMembers.AsNoTracking()
                                 join u in db.Users.AsNoTracking() on gm.UserId equals u.Id
                                 join m in db.CompanyMemberships.AsNoTracking() on new { gm.CompanyId, gm.UserId } equals new { m.CompanyId, m.UserId }
                                 where gm.GroupId == groupItem.Id && m.IsActive
                                 orderby u.DisplayName
                                 select new MemberRow(u.Id, u.DisplayName, m.Role)).ToListAsync();
            rows.Add(new GroupRow(groupItem.Id, groupItem.Code, groupItem.Name, groupItem.GroupType, groupItem.Description,
                groupItem.ManagerUserId, groupItem.ManagerUserId is not null && names.TryGetValue(groupItem.ManagerUserId, out var manager) ? manager : "—",
                groupItem.IsActive, members));
        }
        Groups = rows;
        ActiveGroups = groups.Count(x => x.IsActive);
        TotalMembers = rows.Sum(x => x.Members.Count);
    }
}
