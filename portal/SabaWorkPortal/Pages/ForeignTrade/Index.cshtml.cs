using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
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
    public sealed class CreateInput
    {
        [Required, StringLength(60)] public string ExportContractNumber { get; set; } = "";
        [Required] public int? SalesOrderId { get; set; }
        [StringLength(80)] public string BuyerReference { get; set; } = "";
        [Required, StringLength(100)] public string DestinationCountry { get; set; } = "";
        [StringLength(120)] public string DestinationPort { get; set; } = "";
        [Required, StringLength(3, MinimumLength = 3)] public string IncotermsCode { get; set; } = "";
        [StringLength(40)] public string PaymentInstrument { get; set; } = "";
        [StringLength(160)] public string CustomsBroker { get; set; } = "";
        [StringLength(80)] public string ExportLicenseNumber { get; set; } = "";
        public DateTime? PlannedShipmentDateUtc { get; set; }
        [StringLength(2000)] public string Notes { get; set; } = "";
    }

    [BindProperty] public CreateInput Input { get; set; } = new();
    public IReadOnlyList<SelectListItem> AvailableSalesOrders { get; private set; } = [];
    public IReadOnlyList<ForeignExportOrderListItem> Orders { get; private set; } = [];
    public string? Notice { get; private set; }

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        await LoadAsync(companyId, cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        Input.ExportContractNumber = (Input.ExportContractNumber ?? "").Trim();
        Input.BuyerReference = (Input.BuyerReference ?? "").Trim();
        Input.DestinationCountry = (Input.DestinationCountry ?? "").Trim();
        Input.DestinationPort = (Input.DestinationPort ?? "").Trim();
        Input.IncotermsCode = (Input.IncotermsCode ?? "").Trim().ToUpperInvariant();
        Input.PaymentInstrument = (Input.PaymentInstrument ?? "").Trim();
        Input.CustomsBroker = (Input.CustomsBroker ?? "").Trim();
        Input.ExportLicenseNumber = (Input.ExportLicenseNumber ?? "").Trim();
        Input.Notes = (Input.Notes ?? "").Trim();

        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var salesOrder = await db.SalesOrders
            .FirstOrDefaultAsync(x => x.CompanyId == companyId
                && x.Id == Input.SalesOrderId
                && x.Status == SalesOrderStatus.Confirmed, cancellationToken);

        if (salesOrder is null)
        {
            ModelState.AddModelError("Input.SalesOrderId", "فقط سفارش فروش قطعی‌شده همین شرکت قابل تبدیل به قرارداد صادراتی است.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var duplicate = await db.ForeignExportOrders.AnyAsync(
            x => x.CompanyId == companyId && x.ExportContractNumber == Input.ExportContractNumber,
            cancellationToken);
        if (duplicate)
        {
            ModelState.AddModelError("Input.ExportContractNumber", "شماره قرارداد در این شرکت قبلاً ثبت شده است.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var now = DateTime.UtcNow;
        db.ForeignExportOrders.Add(new ForeignExportOrder
        {
            CompanyId = companyId,
            SalesOrderId = salesOrder.Id,
            ExportContractNumber = Input.ExportContractNumber,
            BuyerReference = Input.BuyerReference,
            DestinationCountry = Input.DestinationCountry,
            DestinationPort = Input.DestinationPort,
            IncotermsCode = Input.IncotermsCode,
            PaymentInstrument = Input.PaymentInstrument,
            CustomsBroker = Input.CustomsBroker,
            ExportLicenseNumber = Input.ExportLicenseNumber,
            Notes = Input.Notes,
            PlannedShipmentDateUtc = Input.PlannedShipmentDateUtc is DateTime plannedDate\n                ? DateTime.SpecifyKind(plannedDate.Date, DateTimeKind.Utc)\n                : null,
            Status = ForeignExportOrderStatus.Draft,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { created = true });
    }

    private async Task LoadAsync(int companyId, CancellationToken cancellationToken)
    {
        var salesOrders = await db.SalesOrders
            .AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == SalesOrderStatus.Confirmed)
            .OrderByDescending(x => x.OrderDateUtc)
            .Select(x => new { x.Id, x.OrderNumber })
            .ToListAsync(cancellationToken);
        AvailableSalesOrders = salesOrders
            .Select(x => new SelectListItem(x.OrderNumber, x.Id.ToString()))
            .ToArray();

        var rows = await db.ForeignExportOrders
            .AsNoTracking()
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

        Orders = rows.Select(x => new ForeignExportOrderListItem(
            x.Id,
            x.ExportContractNumber,
            x.SalesOrderNumber,
            x.DestinationCountry,
            x.DestinationPort,
            x.ExportLicenseNumber,
            GetStatusTitle(x.Status))).ToArray();

        Notice = Request.Query.ContainsKey("created") ? "قرارداد صادراتی با موفقیت ثبت شد." : null;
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
