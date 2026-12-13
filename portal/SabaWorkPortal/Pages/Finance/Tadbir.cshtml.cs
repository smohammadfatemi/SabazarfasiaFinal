using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class TadbirModel(
    TadbirFinanceReadService tadbirFinance,
    MenuPermissionService menuPermissions,
    ILogger<TadbirModel> logger) : PageModel
{
    public bool IsConfigured { get; private set; }
    public TadbirFinanceOverview? Overview { get; private set; }
    public string StatusTitle { get; private set; } = "";
    public string StatusMessage { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();

        IsConfigured = tadbirFinance.IsConfigured;
        if (!IsConfigured)
        {
            StatusTitle = "اتصال مالی تدبیر هنوز پیکربندی نشده است";
            StatusMessage = "برای فعال‌سازی، حساب اختصاصی فقط‌خواندنی با دسترسی محدود به جداول مالی ASABACOLL لازم است. از حساب مدیر پایگاه داده یا حساب دارای مجوز نوشتن استفاده نمی‌شود.";
            return Page();
        }

        try
        {
            Overview = await tadbirFinance.GetOverviewAsync(cancellationToken);
            StatusTitle = "اتصال امن فقط‌خواندنی برقرار است";
            StatusMessage = "ساختار مالی تدبیر دریافت شد. هیچ داده‌ای در سامانه مبدأ تغییر نمی‌کند.";
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Tadbir finance read-only integration check failed.");
            StatusTitle = "اتصال مالی تأیید نشد";
            StatusMessage = ex.Message;
        }

        return Page();
    }
}
