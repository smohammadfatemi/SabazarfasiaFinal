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

    public sealed class CreateCustomsInput
    {
        [Required, StringLength(50)] public string DeclarationNumber { get; set; } = "";
        [Required] public int? ForeignExportOrderId { get; set; }
        [StringLength(50)] public string? CustomsSerialNumber { get; set; }
        [Required, RegularExpression(@"^[0-9]{6,12}$")] public string HsCode { get; set; } = "";
        [Required, StringLength(500)] public string GoodsDescription { get; set; } = "";
        [Required, StringLength(120)] public string CustomsOffice { get; set; } = "";
        [Required, StringLength(100)] public string CountryOfOrigin { get; set; } = "";
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal DeclaredValue { get; set; }
        [Required, RegularExpression(@"^[A-Za-z]{3}$")] public string DeclaredValueCurrencyCode { get; set; } = "";
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal NetWeightKg { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999")] public decimal GrossWeightKg { get; set; }
        [Range(1, int.MaxValue)] public int PackageCount { get; set; } = 1;
        [StringLength(2000)] public string PermitReferences { get; set; } = "";
        [StringLength(2000)] public string Notes { get; set; } = "";
    }

    public sealed class ChangeCustomsStatusInput
    {
        [Range(1, int.MaxValue)] public int DeclarationId { get; set; }
        [Required] public ForeignCustomsDeclarationStatus? NewStatus { get; set; }
        [StringLength(1000)] public string Note { get; set; } = "";
    }

    [BindProperty] public ChangeCustomsStatusInput StatusInput { get; set; } = new();
    public IReadOnlyList<CustomsStatusEventListItem> CustomsStatusHistory { get; private set; } = [];
    [BindProperty] public CreateInput Input { get; set; } = new();
    [BindProperty] public CreateCustomsInput CustomsInput { get; set; } = new();
    public IReadOnlyList<SelectListItem> AvailableSalesOrders { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableExportOrders { get; private set; } = [];
    public IReadOnlyList<ForeignExportOrderListItem> Orders { get; private set; } = [];
    public IReadOnlyList<CustomsDeclarationListItem> CustomsDeclarations { get; private set; } = [];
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

        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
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

    public async Task<IActionResult> OnPostCreateCustomsAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        CustomsInput.DeclarationNumber = (CustomsInput.DeclarationNumber ?? "").Trim();
        CustomsInput.CustomsSerialNumber = string.IsNullOrWhiteSpace(CustomsInput.CustomsSerialNumber) ? null : CustomsInput.CustomsSerialNumber.Trim();
        CustomsInput.HsCode = (CustomsInput.HsCode ?? "").Trim();
        CustomsInput.GoodsDescription = (CustomsInput.GoodsDescription ?? "").Trim();
        CustomsInput.CustomsOffice = (CustomsInput.CustomsOffice ?? "").Trim();
        CustomsInput.CountryOfOrigin = (CustomsInput.CountryOfOrigin ?? "").Trim();
        CustomsInput.DeclaredValueCurrencyCode = (CustomsInput.DeclaredValueCurrencyCode ?? "").Trim().ToUpperInvariant();
        CustomsInput.PermitReferences = (CustomsInput.PermitReferences ?? "").Trim();
        CustomsInput.Notes = (CustomsInput.Notes ?? "").Trim();

        if (CustomsInput.GrossWeightKg < CustomsInput.NetWeightKg)
            ModelState.AddModelError("CustomsInput.GrossWeightKg", "وزن ناخالص نمی‌تواند کمتر از وزن خالص باشد.");

        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("StatusInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var exportOrder = await db.ForeignExportOrders
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == CustomsInput.ForeignExportOrderId, cancellationToken);
        if (exportOrder is null)
        {
            ModelState.AddModelError("CustomsInput.ForeignExportOrderId", "قرارداد صادراتی انتخاب‌شده معتبر نیست.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        if (await db.ForeignCustomsDeclarations.AnyAsync(x => x.CompanyId == companyId && x.DeclarationNumber == CustomsInput.DeclarationNumber, cancellationToken))
        {
            ModelState.AddModelError("CustomsInput.DeclarationNumber", "شماره اظهارنامه در این شرکت قبلاً ثبت شده است.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        if (!string.IsNullOrWhiteSpace(CustomsInput.CustomsSerialNumber)
            && await db.ForeignCustomsDeclarations.AnyAsync(x => x.CompanyId == companyId && x.CustomsSerialNumber == CustomsInput.CustomsSerialNumber, cancellationToken))
        {
            ModelState.AddModelError("CustomsInput.CustomsSerialNumber", "شماره کوتاژ در این شرکت قبلاً ثبت شده است.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var now = DateTime.UtcNow;
        db.ForeignCustomsDeclarations.Add(new ForeignCustomsDeclaration
        {
            CompanyId = companyId,
            ForeignExportOrderId = exportOrder.Id,
            DeclarationNumber = CustomsInput.DeclarationNumber,
            CustomsSerialNumber = CustomsInput.CustomsSerialNumber,
            HsCode = CustomsInput.HsCode,
            GoodsDescription = CustomsInput.GoodsDescription,
            CustomsOffice = CustomsInput.CustomsOffice,
            CountryOfOrigin = CustomsInput.CountryOfOrigin,
            DeclaredValue = CustomsInput.DeclaredValue,
            DeclaredValueCurrencyCode = CustomsInput.DeclaredValueCurrencyCode,
            NetWeightKg = CustomsInput.NetWeightKg,
            GrossWeightKg = CustomsInput.GrossWeightKg,
            PackageCount = CustomsInput.PackageCount,
            Status = ForeignCustomsDeclarationStatus.Draft,
            PermitReferences = CustomsInput.PermitReferences,
            Notes = CustomsInput.Notes,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { customsCreated = true });
    }

    public async Task<IActionResult> OnPostChangeCustomsStatusAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        StatusInput.Note = (StatusInput.Note ?? "").Trim();
        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("CustomsInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var declaration = await db.ForeignCustomsDeclarations
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == StatusInput.DeclarationId, cancellationToken);
        if (declaration is null)
            return NotFound();

        var next = StatusInput.NewStatus!.Value;
        var current = declaration.Status;
        var allowed = current switch
        {
            ForeignCustomsDeclarationStatus.Draft => next is ForeignCustomsDeclarationStatus.Submitted or ForeignCustomsDeclarationStatus.Cancelled,
            ForeignCustomsDeclarationStatus.Submitted => next is ForeignCustomsDeclarationStatus.UnderReview or ForeignCustomsDeclarationStatus.NeedsCorrection or ForeignCustomsDeclarationStatus.Cancelled,
            ForeignCustomsDeclarationStatus.UnderReview => next is ForeignCustomsDeclarationStatus.NeedsCorrection or ForeignCustomsDeclarationStatus.Cleared or ForeignCustomsDeclarationStatus.Cancelled,
            ForeignCustomsDeclarationStatus.NeedsCorrection => next is ForeignCustomsDeclarationStatus.Submitted or ForeignCustomsDeclarationStatus.Cancelled,
            _ => false
        };
        if (!allowed)
        {
            ModelState.AddModelError("StatusInput.NewStatus", "انتقال انتخاب‌شده با گردش‌کار پرونده سازگار نیست.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var now = DateTime.UtcNow;
        declaration.Status = next;
        declaration.UpdatedAtUtc = now;
        if (next == ForeignCustomsDeclarationStatus.Submitted && declaration.SubmittedAtUtc is null)
            declaration.SubmittedAtUtc = now;
        if (next == ForeignCustomsDeclarationStatus.Cleared)
            declaration.ClearedAtUtc = now;

        db.ForeignCustomsStatusEvents.Add(new ForeignCustomsStatusEvent
        {
            CompanyId = companyId,
            ForeignCustomsDeclarationId = declaration.Id,
            FromStatus = current,
            ToStatus = next,
            Note = StatusInput.Note,
            ChangedByUserId = userId,
            ChangedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { statusChanged = true });
    }

    private void RemoveModelStatePrefix(string prefix)
    {
        foreach (var key in ModelState.Keys
            .Where(key => key.Equals(prefix, StringComparison.OrdinalIgnoreCase)
                || key.StartsWith(prefix + ".", StringComparison.OrdinalIgnoreCase))
            .ToArray())
        {
            ModelState.Remove(key);
        }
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

        var exportOrders = await db.ForeignExportOrders
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.ExportContractNumber })
            .ToListAsync(cancellationToken);
        AvailableExportOrders = exportOrders
            .Select(x => new SelectListItem(x.ExportContractNumber, x.Id.ToString()))
            .ToArray();

        var customsRows = await db.ForeignCustomsDeclarations
            .AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new
            {
                x.Id,
                x.DeclarationNumber,
                x.CustomsSerialNumber,
                x.HsCode,
                x.GoodsDescription,
                ContractNumber = x.ExportOrder!.ExportContractNumber,
                x.Status
            })
            .ToListAsync(cancellationToken);
        CustomsDeclarations = customsRows.Select(x => new CustomsDeclarationListItem(
            x.Id,
            x.DeclarationNumber,
            x.CustomsSerialNumber ?? "",
            x.HsCode,
            x.GoodsDescription,
            x.ContractNumber,
            GetCustomsStatusTitle(x.Status))).ToArray();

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

        var statusEvents = await db.ForeignCustomsStatusEvents
            .AsNoTracking()
            .OrderByDescending(x => x.ChangedAtUtc)
            .Take(50)
            .Select(x => new { x.Declaration!.DeclarationNumber, x.FromStatus, x.ToStatus, x.Note, x.ChangedAtUtc })
            .ToListAsync(cancellationToken);
        CustomsStatusHistory = statusEvents.Select(x => new CustomsStatusEventListItem(
            x.DeclarationNumber, GetCustomsStatusTitle(x.FromStatus), GetCustomsStatusTitle(x.ToStatus), x.Note, x.ChangedAtUtc)).ToArray();

        Notice = Request.Query.ContainsKey("statusChanged")
            ? "وضعیت پرونده گمرکی تغییر کرد و در سوابق ثبت شد."
            : Request.Query.ContainsKey("customsCreated")
                ? "پرونده گمرکی با موفقیت ثبت شد."
                : Request.Query.ContainsKey("created") ? "قرارداد صادراتی با موفقیت ثبت شد." : null;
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

    private static string GetCustomsStatusTitle(ForeignCustomsDeclarationStatus status) => status switch
    {
        ForeignCustomsDeclarationStatus.Draft => "پیش‌نویس",
        ForeignCustomsDeclarationStatus.Submitted => "ثبت‌شده",
        ForeignCustomsDeclarationStatus.UnderReview => "در حال بررسی",
        ForeignCustomsDeclarationStatus.NeedsCorrection => "نیازمند اصلاح",
        ForeignCustomsDeclarationStatus.Cleared => "ترخیص‌شده",
        ForeignCustomsDeclarationStatus.Cancelled => "لغوشده",
        _ => "نامشخص"
    };
}

public sealed record CustomsDeclarationListItem(
    int Id,
    string DeclarationNumber,
    string CustomsSerialNumber,
    string HsCode,
    string GoodsDescription,
    string ContractNumber,
    string StatusTitle);

public sealed record CustomsStatusEventListItem(
    string DeclarationNumber,
    string FromStatusTitle,
    string ToStatusTitle,
    string Note,
    DateTime ChangedAtUtc);

public sealed record ForeignExportOrderListItem(
    int Id,
    string ContractNumber,
    string SalesOrderNumber,
    string DestinationCountry,
    string DestinationPort,
    string ExportLicenseNumber,
    string StatusTitle);
