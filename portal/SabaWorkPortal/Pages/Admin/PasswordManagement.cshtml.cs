using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Admin;

[Authorize]
public sealed class PasswordManagementModel(UserManager<PortalUser> users, PortalDbContext db) : PageModel
{
    [BindProperty] public string TargetUserId { get; set; } = "";
    [BindProperty] public string NewPassword { get; set; } = "";
    [BindProperty] public string ConfirmPassword { get; set; } = "";
    [BindProperty] public string Reason { get; set; } = "";
    public string? Message { get; private set; }
    public IReadOnlyList<UserChoice> Members { get; private set; } = [];

    public sealed record UserChoice(string Id, string UserName, string DisplayName, string? Email);

    public async Task<IActionResult> OnGetAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        await LoadMembersAsync();
        return Page();
    }

    [EnableRateLimiting("AccountRecovery")]
    public async Task<IActionResult> OnPostResetAsync(CancellationToken cancellationToken)
    {
        if (!await CanManageAsync()) return Forbid();
        var companyId = db.CurrentCompanyId;
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(actorId)) return Forbid();

        var target = await (
            from membership in db.CompanyMemberships.AsNoTracking()
            join account in db.Users.AsNoTracking() on membership.UserId equals account.Id
            where membership.CompanyId == companyId.Value
                && membership.IsActive
                && account.Id == TargetUserId
            select account).SingleOrDefaultAsync(cancellationToken);

        if (target is null)
            ModelState.AddModelError(nameof(TargetUserId), "کاربر انتخاب‌شده عضو فعال شرکت جاری نیست.");
        else if (!await users.HasPasswordAsync(target))
            ModelState.AddModelError(nameof(TargetUserId), "این حساب گذرواژه محلی ندارد؛ حساب‌های دامنه باید از طریق Active Directory مدیریت شوند.");
        if (NewPassword != ConfirmPassword)
            ModelState.AddModelError(nameof(ConfirmPassword), "تکرار گذرواژه با گذرواژه جدید مطابقت ندارد.");
        if (string.IsNullOrWhiteSpace(Reason) || Reason.Trim().Length is < 3 or > 200)
            ModelState.AddModelError(nameof(Reason), "علت بازنشانی را بین ۳ تا ۲۰۰ نویسه وارد کنید.");

        if (!ModelState.IsValid || target is null)
        {
            await LoadMembersAsync();
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var token = await users.GeneratePasswordResetTokenAsync(target);
        var result = await users.ResetPasswordAsync(target, token, NewPassword);
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown";

        if (!result.Succeeded)
        {
            await transaction.RollbackAsync(cancellationToken);
            db.ActivityLogs.Add(new PortalActivityLog
            {
                CompanyId = companyId.Value,
                UserId = actorId,
                ActionKey = "security.password.admin_reset.failed",
                Description = $"Administrator password reset failed; target={target.UserName}; codes={string.Join(",", result.Errors.Select(x => x.Code))}; ip={ip}",
                EntityType = "PortalUser",
                EntityId = target.Id,
                OccurredAt = DateTime.UtcNow
            });
            await db.SaveChangesAsync(cancellationToken);
            foreach (var error in result.Errors)
                ModelState.AddModelError(string.Empty, error.Description);
            await LoadMembersAsync();
            return Page();
        }

        await users.ResetAccessFailedCountAsync(target);
        await users.SetLockoutEndDateAsync(target, null);
        await users.UpdateSecurityStampAsync(target);
        db.ActivityLogs.Add(new PortalActivityLog
        {
            CompanyId = companyId.Value,
            UserId = actorId,
            ActionKey = "security.password.admin_reset.succeeded",
            Description = $"Administrator password reset succeeded; target={target.UserName}; reason={Reason.Trim()}; ip={ip}",
            EntityType = "PortalUser",
            EntityId = target.Id,
            OccurredAt = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        NewPassword = ConfirmPassword = "";
        Message = $"گذرواژه حساب {target.UserName} با موفقیت بازنشانی شد. گذرواژه موقت را به‌صورت امن و خارج از سامانه به کاربر تحویل دهید.";
        ModelState.Clear();
        await LoadMembersAsync();
        return Page();
    }

    private async Task<bool> CanManageAsync()
    {
        if (User.IsInRole("SuperAdmin")) return db.CurrentCompanyId is > 0;
        var companyId = db.CurrentCompanyId;
        var actorId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (companyId is null || string.IsNullOrWhiteSpace(actorId)) return false;
        return await db.CompanyMemberships.AsNoTracking().AnyAsync(
            x => x.CompanyId == companyId && x.UserId == actorId && x.IsActive && x.Role == "CompanyAdmin",
            HttpContext.RequestAborted);
    }

    private async Task LoadMembersAsync()
    {
        var companyId = db.CurrentCompanyId;
        if (companyId is null) return;
        Members = await (
            from membership in db.CompanyMemberships.AsNoTracking()
            join account in db.Users.AsNoTracking() on membership.UserId equals account.Id
            where membership.CompanyId == companyId.Value && membership.IsActive
            orderby account.UserName
            select new UserChoice(account.Id, account.UserName ?? "", account.DisplayName, account.Email)
        ).ToListAsync(HttpContext.RequestAborted);
    }
}
