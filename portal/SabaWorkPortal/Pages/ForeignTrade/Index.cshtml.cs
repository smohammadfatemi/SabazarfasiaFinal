using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ForeignTrade;

[Authorize]
public sealed class IndexModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public IReadOnlyList<ForeignExportOrderListItem> Orders { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        var orders = await db.ForeignExportOrders
            .AsNoTracking()
            .Include(x => x.SalesOrder)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.ExportContractNumber,
                SalesOrderNumber = x.SalesOrder!.OrderNumber,
                x.DestinationCountry,
                x.DestinationPort,
                x.ExportLicenseNumber,
                x.Status
            })
            .ToListAsync(cancellationToken);

        Orders = orders.Select(x => new ForeignExportOrderListItem(
            x.Id,
            x.ExportContractNumber,
            x.SalesOrderNumber,
            x.DestinationCountry,
            x.DestinationPort,
            x.ExportLicenseNumber,
            GetStatusTitle(x.Status))).ToArray();

        return Page();
    }

    private static string GetStatusTitle(ForeignExportOrderStatus status) => status switch
    {
        ForeignExportOrderStatus.Draft => "پیش‌نویس",
        ForeignExportOrderStatus.Contracted => "قراردادشده",
        ForeignExportOrderStatus.InProduction => "در حال تولید",
        ForeignExportOrderStatus.ReadyForShipment => "آماده ارسال",
        ForeignExportOrderStatus.Shipped => "ارسال‌شده",
        ForeignExportOrderStatus.Closed => "مختومه",
        ForeignExportOrderStatus.Cancelled => "لغوشده",
        _ => "نامشخص"
    };
}

public sealed record ForeignExportOrderListItem(
    int Id,
    string ContractNumber,
    string SalesOrderNumber,
    string DestinationCountry,
    string DestinationPort,
    string ExportLicenseNumber,
    string StatusTitle);
