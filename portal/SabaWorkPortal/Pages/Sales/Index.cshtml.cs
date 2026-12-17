using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SabaWorkPortal.Pages.Sales;

[Authorize]
public sealed class IndexModel : PageModel
{
    public bool HasSnapshot { get; private set; }
    public int FiscalPeriodId { get; private set; } = 21;
    public string SnapshotLabel { get; private set; } =
        "وب‌سرویس زنده فروش تدبیر هنوز پیکربندی و آزمون نشده است؛ آرشیو تاریخی در داشبورد عملیاتی نمایش داده نمی‌شود.";

    public IActionResult OnGet(int fiscalPeriodId = 21)
    {
        FiscalPeriodId = fiscalPeriodId > 0 ? fiscalPeriodId : 21;
        return Page();
    }
}
