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
        [StringLength(10)] public string PlannedShipmentDate { get; set; } = "";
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
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal DeclaredValue { get; set; }
        [Required, RegularExpression(@"^[A-Za-z]{3}$")] public string DeclaredValueCurrencyCode { get; set; } = "";
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal NetWeightKg { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal GrossWeightKg { get; set; }
        [Range(1, int.MaxValue)] public int PackageCount { get; set; } = 1;
        [StringLength(2000)] public string PermitReferences { get; set; } = "";
        [StringLength(2000)] public string Notes { get; set; } = "";
    }

    public sealed class CreateShipmentInput
    {
        [Required, StringLength(50)] public string ShipmentNumber { get; set; } = "";
        [Range(1, int.MaxValue)] public int? ForeignExportOrderId { get; set; }
        [Range(1, int.MaxValue)] public int? ForeignCustomsDeclarationId { get; set; }
        [Required] public ForeignExportTransportMode? TransportMode { get; set; }
        [Required, StringLength(160)] public string CarrierName { get; set; } = "";
        [StringLength(80)] public string CarrierBookingReference { get; set; } = "";
        [StringLength(100)] public string BillOfLadingNumber { get; set; } = "";
        [StringLength(30)] public string ContainerNumber { get; set; } = "";
        [StringLength(50)] public string SealNumber { get; set; } = "";
        [StringLength(100)] public string VesselOrFlightNumber { get; set; } = "";
        [StringLength(60)] public string VoyageNumber { get; set; } = "";
        [Required, StringLength(120)] public string DeparturePort { get; set; } = "";
        [Required, StringLength(120)] public string DestinationPort { get; set; } = "";
        [StringLength(10)] public string PlannedDepartureDateJalali { get; set; } = "";
        [StringLength(10)] public string EstimatedArrivalDateJalali { get; set; } = "";
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal FreightAmount { get; set; }
        [Required, RegularExpression(@"^[A-Za-z]{3}$")] public string FreightCurrencyCode { get; set; } = "";
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal InsuranceAmount { get; set; }
        [Required, RegularExpression(@"^[A-Za-z]{3}$")] public string InsuranceCurrencyCode { get; set; } = "";
        [Range(1, int.MaxValue)] public int? SalesOrderLineId { get; set; }
        public long? InventoryLotId { get; set; }
        [Range(typeof(decimal), "0.0001", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal Quantity { get; set; }
        [Range(1, int.MaxValue)] public int PackageCount { get; set; } = 1;
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal NetWeightKg { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal GrossWeightKg { get; set; }
        [StringLength(2000)] public string Notes { get; set; } = "";
    }

    public sealed class CreateExchangeCommitmentInput
    {
        [Required, StringLength(60)] public string CommitmentNumber { get; set; } = "";
        [Range(1, int.MaxValue)] public int? ForeignExportOrderId { get; set; }
        [Required, RegularExpression(@"^[A-Za-z]{3}$")] public string CurrencyCode { get; set; } = "";
        [Range(typeof(decimal), "0.0001", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal RequiredAmount { get; set; }
        [StringLength(10)] public string DueDateJalali { get; set; } = "";
        [Required, StringLength(80)] public string ObligationBasis { get; set; } = "Contract";
        [Range(typeof(decimal), "0.0001", "100", ParseLimitsInInvariantCulture = true)] public decimal? ObligationPercent { get; set; }
        [StringLength(2000)] public string Notes { get; set; } = "";
    }

    public sealed class AllocateExchangeReceiptInput
    {
        [Range(1, int.MaxValue)] public int CommitmentId { get; set; }
        [Range(1, int.MaxValue)] public int ReceiptDocumentId { get; set; }
        [Range(typeof(decimal), "0.0001", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal AllocatedAmount { get; set; }
        [Range(typeof(decimal), "0", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal BankFeeAmount { get; set; }
        [StringLength(500)] public string Notes { get; set; } = "";
    }

    public sealed class ReverseExchangeAllocationInput
    {
        [Range(1, int.MaxValue)] public int AllocationId { get; set; }
        [Range(typeof(decimal), "0.0001", "9999999999999999", ParseLimitsInInvariantCulture = true)] public decimal ReversedAmount { get; set; }
        [Required, StringLength(1000)] public string Reason { get; set; } = "";
    }

    public sealed class ChangeCustomsStatusInput
    {
        [Range(1, int.MaxValue)] public int DeclarationId { get; set; }
        [Required] public ForeignCustomsDeclarationStatus? NewStatus { get; set; }
        [StringLength(1000)] public string Note { get; set; } = "";
    }

    public sealed class ChangeShipmentStatusInput
    {
        [Range(1, int.MaxValue)] public int ShipmentId { get; set; }
        [Required] public ForeignExportShipmentStatus? NewStatus { get; set; }
        [Range(1, int.MaxValue)] public int? WarehouseLocationId { get; set; }
        [StringLength(1000)] public string Note { get; set; } = "";
    }

    [BindProperty] public CreateExchangeCommitmentInput ExchangeCommitmentInput { get; set; } = new();
    [BindProperty] public AllocateExchangeReceiptInput ExchangeReceiptInput { get; set; } = new();
    [BindProperty] public ReverseExchangeAllocationInput ExchangeReversalInput { get; set; } = new();
    public IReadOnlyList<SelectListItem> AvailableExchangeCommitmentOrders { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableSettledExportReceipts { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableActiveExchangeCommitments { get; private set; } = [];
    public IReadOnlyList<ForeignExportExchangeCommitmentListItem> ExchangeCommitments { get; private set; } = [];
    public IReadOnlyList<ForeignExportExchangeAllocationListItem> ExchangeAllocations { get; private set; } = [];
    [BindProperty] public CreateShipmentInput ShipmentInput { get; set; } = new();
    [BindProperty] public ChangeShipmentStatusInput ShipmentStatusInput { get; set; } = new();
    public IReadOnlyList<SelectListItem> AvailableShipmentLocations { get; private set; } = [];
    public IReadOnlyList<ShipmentStatusEventListItem> ShipmentStatusHistory { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableShipmentOrders { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableShipmentCustoms { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableShipmentLines { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableReleasedLots { get; private set; } = [];
    public IReadOnlyList<ForeignExportShipmentListItem> Shipments { get; private set; } = [];
    [BindProperty] public ChangeCustomsStatusInput StatusInput { get; set; } = new();
    public IReadOnlyList<CustomsStatusEventListItem> CustomsStatusHistory { get; private set; } = [];
    [BindProperty] public CreateInput Input { get; set; } = new();
    [BindProperty] public CreateCustomsInput CustomsInput { get; set; } = new();
    public IReadOnlyList<SelectListItem> AvailableSalesOrders { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AvailableExportOrders { get; private set; } = [];
    public IReadOnlyList<ForeignExportOrderListItem> Orders { get; private set; } = [];
    public IReadOnlyList<CustomsDeclarationListItem> CustomsDeclarations { get; private set; } = [];
    public string? Notice { get; private set; }
    public IReadOnlyList<ForeignTradeInsight> Intelligence { get; private set; } = [];
    [BindProperty] public int? EditingOrderId { get; set; }

    public async Task<IActionResult> OnGetAsync(int? editOrderId, CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();

        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        await LoadAsync(companyId, cancellationToken);
        if (editOrderId is int id && id > 0)
        {
            var order = await db.ForeignExportOrders.AsNoTracking().FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken);
            if (order is null) return NotFound();
            if (order.Status != ForeignExportOrderStatus.Draft) return BadRequest();
            EditingOrderId = order.Id;
            Input = new CreateInput { ExportContractNumber = order.ExportContractNumber, SalesOrderId = order.SalesOrderId, BuyerReference = order.BuyerReference, DestinationCountry = order.DestinationCountry, DestinationPort = order.DestinationPort, IncotermsCode = order.IncotermsCode, PaymentInstrument = order.PaymentInstrument, CustomsBroker = order.CustomsBroker, ExportLicenseNumber = order.ExportLicenseNumber, Notes = order.Notes };
        }
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(CancellationToken cancellationToken)
    {
        if (EditingOrderId.HasValue) return await OnPostUpdateAsync(cancellationToken);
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
        Input.PlannedShipmentDate = (Input.PlannedShipmentDate ?? "").Trim();
        Input.Notes = (Input.Notes ?? "").Trim();

        DateTime? plannedShipmentUtc = null;
        if (!string.IsNullOrWhiteSpace(Input.PlannedShipmentDate))
        {
            if (!PersianDateParser.TryParseDate(Input.PlannedShipmentDate, out var plannedDate))
                ModelState.AddModelError("Input.PlannedShipmentDate", "تاریخ ارسال را به‌صورت شمسی و با قالب سال/ماه/روز وارد کنید.");
            else
                plannedShipmentUtc = DateTime.SpecifyKind(plannedDate.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
        }

        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
        RemoveModelStatePrefix("ExchangeReversalInput");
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
            PlannedShipmentDateUtc = plannedShipmentUtc,
            Status = ForeignExportOrderStatus.Draft,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { created = true });
    }

    public async Task<IActionResult> OnPostUpdateAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        if (EditingOrderId is not int id || id <= 0) return BadRequest();
        Input.ExportContractNumber = (Input.ExportContractNumber ?? "").Trim();
        Input.BuyerReference = (Input.BuyerReference ?? "").Trim();
        Input.DestinationCountry = (Input.DestinationCountry ?? "").Trim();
        Input.DestinationPort = (Input.DestinationPort ?? "").Trim();
        Input.IncotermsCode = (Input.IncotermsCode ?? "").Trim().ToUpperInvariant();
        Input.PaymentInstrument = (Input.PaymentInstrument ?? "").Trim();
        Input.CustomsBroker = (Input.CustomsBroker ?? "").Trim();
        Input.ExportLicenseNumber = (Input.ExportLicenseNumber ?? "").Trim();
        Input.Notes = (Input.Notes ?? "").Trim();
        foreach (var prefix in new[] { "CustomsInput", "StatusInput", "ShipmentInput", "ShipmentStatusInput", "ExchangeCommitmentInput", "ExchangeReceiptInput", "ExchangeReversalInput" }) RemoveModelStatePrefix(prefix);
        if (!ModelState.IsValid) { EditingOrderId = id; await LoadAsync(companyId, cancellationToken); return Page(); }
        var order = await db.ForeignExportOrders.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, cancellationToken);
        if (order is null) return NotFound();
        if (order.Status != ForeignExportOrderStatus.Draft) return BadRequest();
        var salesOrder = await db.SalesOrders.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == Input.SalesOrderId && x.Status == SalesOrderStatus.Confirmed, cancellationToken);
        if (salesOrder is null) ModelState.AddModelError("Input.SalesOrderId", "Sales order must be confirmed.");
        if (await db.ForeignExportOrders.AnyAsync(x => x.CompanyId == companyId && x.Id != id && x.ExportContractNumber == Input.ExportContractNumber, cancellationToken)) ModelState.AddModelError("Input.ExportContractNumber", "Duplicate export contract number.");
        DateTime? plannedDate = order.PlannedShipmentDateUtc;
        if (!string.IsNullOrWhiteSpace(Input.PlannedShipmentDate)) { if (!PersianDateParser.TryParseDate(Input.PlannedShipmentDate, out var parsed)) ModelState.AddModelError("Input.PlannedShipmentDate", "Invalid date."); else plannedDate = DateTime.SpecifyKind(parsed.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc); }
        if (!ModelState.IsValid) { EditingOrderId = id; await LoadAsync(companyId, cancellationToken); return Page(); }
        order.SalesOrderId = salesOrder!.Id; order.ExportContractNumber = Input.ExportContractNumber; order.BuyerReference = Input.BuyerReference; order.DestinationCountry = Input.DestinationCountry; order.DestinationPort = Input.DestinationPort; order.IncotermsCode = Input.IncotermsCode; order.PaymentInstrument = Input.PaymentInstrument; order.CustomsBroker = Input.CustomsBroker; order.ExportLicenseNumber = Input.ExportLicenseNumber; order.Notes = Input.Notes; order.PlannedShipmentDateUtc = plannedDate; order.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return RedirectToPage(new { updated = true });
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
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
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
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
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

    public async Task<IActionResult> OnPostCreateShipmentAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        ShipmentInput.ShipmentNumber = (ShipmentInput.ShipmentNumber ?? "").Trim();
        ShipmentInput.CarrierName = (ShipmentInput.CarrierName ?? "").Trim();
        ShipmentInput.CarrierBookingReference = (ShipmentInput.CarrierBookingReference ?? "").Trim();
        ShipmentInput.BillOfLadingNumber = (ShipmentInput.BillOfLadingNumber ?? "").Trim();
        ShipmentInput.ContainerNumber = (ShipmentInput.ContainerNumber ?? "").Trim();
        ShipmentInput.SealNumber = (ShipmentInput.SealNumber ?? "").Trim();
        ShipmentInput.VesselOrFlightNumber = (ShipmentInput.VesselOrFlightNumber ?? "").Trim();
        ShipmentInput.VoyageNumber = (ShipmentInput.VoyageNumber ?? "").Trim();
        ShipmentInput.DeparturePort = (ShipmentInput.DeparturePort ?? "").Trim();
        ShipmentInput.DestinationPort = (ShipmentInput.DestinationPort ?? "").Trim();
        ShipmentInput.PlannedDepartureDateJalali = (ShipmentInput.PlannedDepartureDateJalali ?? "").Trim();
        ShipmentInput.EstimatedArrivalDateJalali = (ShipmentInput.EstimatedArrivalDateJalali ?? "").Trim();
        ShipmentInput.FreightCurrencyCode = (ShipmentInput.FreightCurrencyCode ?? "").Trim().ToUpperInvariant();
        ShipmentInput.InsuranceCurrencyCode = (ShipmentInput.InsuranceCurrencyCode ?? "").Trim().ToUpperInvariant();
        ShipmentInput.Notes = (ShipmentInput.Notes ?? "").Trim();

        DateTime? plannedDepartureAtUtc = null;
        DateTime? estimatedArrivalAtUtc = null;
        if (!string.IsNullOrWhiteSpace(ShipmentInput.PlannedDepartureDateJalali))
        {
            if (PersianDateParser.TryParseDate(ShipmentInput.PlannedDepartureDateJalali, out var plannedDeparture))
                plannedDepartureAtUtc = DateTime.SpecifyKind(plannedDeparture.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            else
                ModelState.AddModelError("ShipmentInput.PlannedDepartureDateJalali", "\u062a\u0627\u0631\u06cc\u062e \u062d\u0631\u06a9\u062a \u0631\u0627 \u0628\u0647 \u0635\u0648\u0631\u062a \u0634\u0645\u0633\u06cc \u0648 \u0628\u0627 \u0642\u0627\u0644\u0628 \u0633\u0627\u0644/\u0645\u0627\u0647/\u0631\u0648\u0632 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.");
        }
        if (!string.IsNullOrWhiteSpace(ShipmentInput.EstimatedArrivalDateJalali))
        {
            if (PersianDateParser.TryParseDate(ShipmentInput.EstimatedArrivalDateJalali, out var estimatedArrival))
                estimatedArrivalAtUtc = DateTime.SpecifyKind(estimatedArrival.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc);
            else
                ModelState.AddModelError("ShipmentInput.EstimatedArrivalDateJalali", "\u062a\u0627\u0631\u06cc\u062e \u0631\u0633\u06cc\u062f\u0646 \u0631\u0627 \u0628\u0647 \u0635\u0648\u0631\u062a \u0634\u0645\u0633\u06cc \u0648 \u0628\u0627 \u0642\u0627\u0644\u0628 \u0633\u0627\u0644/\u0645\u0627\u0647/\u0631\u0648\u0632 \u0648\u0627\u0631\u062f \u06a9\u0646\u06cc\u062f.");
        }
        if (plannedDepartureAtUtc.HasValue && estimatedArrivalAtUtc.HasValue
            && estimatedArrivalAtUtc.Value < plannedDepartureAtUtc.Value)
            ModelState.AddModelError("ShipmentInput.EstimatedArrivalDateJalali", "\u062a\u0627\u0631\u06cc\u062e \u0631\u0633\u06cc\u062f\u0646 \u0646\u0645\u06cc\u200c\u062a\u0648\u0627\u0646\u062f \u0642\u0628\u0644 \u0627\u0632 \u062a\u0627\u0631\u06cc\u062e \u062d\u0631\u06a9\u062a \u0628\u0627\u0634\u062f.");
        if (ShipmentInput.GrossWeightKg < ShipmentInput.NetWeightKg)
            ModelState.AddModelError("ShipmentInput.GrossWeightKg", "وزن ناخالص نمی‌تواند کمتر از وزن خالص باشد.");
        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var exportOrder = await db.ForeignExportOrders
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ShipmentInput.ForeignExportOrderId, cancellationToken);
        if (exportOrder is null)
        {
            ModelState.AddModelError("ShipmentInput.ForeignExportOrderId", "قرارداد صادراتی معتبر نیست.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var customs = await db.ForeignCustomsDeclarations.FirstOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == ShipmentInput.ForeignCustomsDeclarationId
                && x.ForeignExportOrderId == exportOrder.Id, cancellationToken);
        if (customs is null || customs.Status == ForeignCustomsDeclarationStatus.Cancelled)
        {
            ModelState.AddModelError("ShipmentInput.ForeignCustomsDeclarationId", "اظهارنامه انتخاب‌شده به این قرارداد تعلق ندارد یا لغو شده است.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var line = await db.SalesOrderLines.FirstOrDefaultAsync(
            x => x.CompanyId == companyId && x.SalesOrderId == exportOrder.SalesOrderId
                && x.Id == ShipmentInput.SalesOrderLineId, cancellationToken);
        if (line is null)
        {
            ModelState.AddModelError("ShipmentInput.SalesOrderLineId", "ردیف کالا متعلق به سفارش فروش این قرارداد نیست.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var alreadyPlanned = await db.ForeignExportShipmentLines
            .Where(x => x.CompanyId == companyId && x.SalesOrderLineId == line.Id
                && db.ForeignExportShipments.Any(s => s.CompanyId == companyId && s.Id == x.ShipmentId
                    && s.Status != ForeignExportShipmentStatus.Cancelled))
            .SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0m;
        if (ShipmentInput.Quantity + alreadyPlanned > line.Quantity)
        {
            ModelState.AddModelError("ShipmentInput.Quantity", "مقدار این محموله از مانده قابل تخصیص ردیف سفارش بیشتر است.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        if (ShipmentInput.InventoryLotId.HasValue)
        {
            if (line.InventoryItemId is not int inventoryItemId)
            {
                ModelState.AddModelError("ShipmentInput.InventoryLotId", "این ردیف سفارش به کالای انباری متصل نیست.");
                await tx.RollbackAsync(cancellationToken);
                await LoadAsync(companyId, cancellationToken);
                return Page();
            }
            var lot = await db.InventoryLots.FirstOrDefaultAsync(x => x.CompanyId == companyId
                && x.Id == ShipmentInput.InventoryLotId && x.InventoryItemId == inventoryItemId
                && x.QualityStatus == InventoryLotQualityStatus.Released, cancellationToken);
            if (lot is null)
            {
                ModelState.AddModelError("ShipmentInput.InventoryLotId", "لات انتخاب‌شده متعلق به همین کالا نیست یا مجوز مصرف ندارد.");
                await tx.RollbackAsync(cancellationToken);
                await LoadAsync(companyId, cancellationToken);
                return Page();
            }
        }

        if (await db.ForeignExportShipments.AnyAsync(x => x.CompanyId == companyId
            && x.ShipmentNumber == ShipmentInput.ShipmentNumber, cancellationToken))
        {
            ModelState.AddModelError("ShipmentInput.ShipmentNumber", "شماره محموله در این شرکت قبلاً ثبت شده است.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var now = DateTime.UtcNow;
        var shipment = new ForeignExportShipment
        {
            CompanyId = companyId,
            SalesOrderId = exportOrder.SalesOrderId,
            ForeignExportOrderId = exportOrder.Id,
            ForeignCustomsDeclarationId = customs.Id,
            ShipmentNumber = ShipmentInput.ShipmentNumber,
            TransportMode = ShipmentInput.TransportMode!.Value,
            Status = ForeignExportShipmentStatus.Draft,
            CarrierName = ShipmentInput.CarrierName,
            CarrierBookingReference = ShipmentInput.CarrierBookingReference,
            BillOfLadingNumber = ShipmentInput.BillOfLadingNumber,
            ContainerNumber = ShipmentInput.ContainerNumber,
            SealNumber = ShipmentInput.SealNumber,
            VesselOrFlightNumber = ShipmentInput.VesselOrFlightNumber,
            VoyageNumber = ShipmentInput.VoyageNumber,
            DeparturePort = ShipmentInput.DeparturePort,
            DestinationPort = ShipmentInput.DestinationPort,
            PlannedDepartureAtUtc = plannedDepartureAtUtc,
            EstimatedArrivalAtUtc = estimatedArrivalAtUtc,
            FreightAmount = ShipmentInput.FreightAmount,
            FreightCurrencyCode = ShipmentInput.FreightCurrencyCode,
            InsuranceAmount = ShipmentInput.InsuranceAmount,
            InsuranceCurrencyCode = ShipmentInput.InsuranceCurrencyCode,
            Notes = ShipmentInput.Notes,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
            Lines =
            [
                new ForeignExportShipmentLine
                {
                    CompanyId = companyId,
                    SalesOrderId = exportOrder.SalesOrderId,
                    SalesOrderLineId = line.Id,
                    InventoryItemId = line.InventoryItemId,
                    InventoryLotId = ShipmentInput.InventoryLotId,
                    ProductCodeSnapshot = line.ProductCode,
                    ProductNameSnapshot = line.ProductNameSnapshot,
                    Unit = line.Unit,
                    Quantity = ShipmentInput.Quantity,
                    PackageCount = ShipmentInput.PackageCount,
                    NetWeightKg = ShipmentInput.NetWeightKg,
                    GrossWeightKg = ShipmentInput.GrossWeightKg
                }
            ]
        };
        db.ForeignExportShipments.Add(shipment);
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return RedirectToPage(new { shipmentCreated = true });
    }

    public async Task<IActionResult> OnPostChangeShipmentStatusAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        ShipmentStatusInput.Note = (ShipmentStatusInput.Note ?? "").Trim();
        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var next = ShipmentStatusInput.NewStatus!.Value;
        if (next == ForeignExportShipmentStatus.Dispatched
            && !await menuPermissions.CanAccessAsync(User, "Warehouse", cancellationToken))
            return Forbid();

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var shipment = await db.ForeignExportShipments
            .Include(x => x.Lines)
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ShipmentStatusInput.ShipmentId, cancellationToken);
        if (shipment is null)
            return NotFound();

        var current = shipment.Status;
        var allowed = current switch
        {
            ForeignExportShipmentStatus.Draft => next is ForeignExportShipmentStatus.Booked or ForeignExportShipmentStatus.Cancelled,
            ForeignExportShipmentStatus.Booked => next is ForeignExportShipmentStatus.CustomsCleared or ForeignExportShipmentStatus.Cancelled,
            ForeignExportShipmentStatus.CustomsCleared => next is ForeignExportShipmentStatus.Dispatched or ForeignExportShipmentStatus.Cancelled,
            ForeignExportShipmentStatus.Dispatched => next == ForeignExportShipmentStatus.InTransit,
            ForeignExportShipmentStatus.InTransit => next == ForeignExportShipmentStatus.Delivered,
            _ => false
        };
        if (!allowed)
        {
            ModelState.AddModelError("ShipmentStatusInput.NewStatus", "انتقال انتخاب‌شده با گردش‌کار محموله سازگار نیست.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var customs = await db.ForeignCustomsDeclarations
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == shipment.ForeignCustomsDeclarationId
                && x.ForeignExportOrderId == shipment.ForeignExportOrderId, cancellationToken);
        if (customs is null)
            return NotFound();
        if (next == ForeignExportShipmentStatus.CustomsCleared
            && customs.Status != ForeignCustomsDeclarationStatus.Cleared)
        {
            ModelState.AddModelError("ShipmentStatusInput.NewStatus", "تا زمانی که اظهارنامه گمرکی همین محموله ترخیص نشده باشد، تأیید ترخیص محموله مجاز نیست.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        var now = DateTime.UtcNow;
        if (next == ForeignExportShipmentStatus.Dispatched)
        {
            if (ShipmentStatusInput.WarehouseLocationId is not int locationId)
            {
                ModelState.AddModelError("ShipmentStatusInput.WarehouseLocationId", "برای خروج قطعی کالا، محل انبار را انتخاب کنید.");
                await tx.RollbackAsync(cancellationToken);
                await LoadAsync(companyId, cancellationToken);
                return Page();
            }

            var location = await db.WarehouseLocations
                .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == locationId && x.IsActive, cancellationToken);
            if (location is null)
            {
                ModelState.AddModelError("ShipmentStatusInput.WarehouseLocationId", "محل انبار معتبر یا فعال نیست.");
                await tx.RollbackAsync(cancellationToken);
                await LoadAsync(companyId, cancellationToken);
                return Page();
            }

            if (shipment.Lines.Count == 0 || shipment.Lines.Any(x => x.InventoryItemId is null || x.InventoryLotId is null))
            {
                ModelState.AddModelError(string.Empty, "خروج قطعی محموله نیازمند اتصال همه ردیف‌های کالایی به کالا و لات انبار است.");
                await tx.RollbackAsync(cancellationToken);
                await LoadAsync(companyId, cancellationToken);
                return Page();
            }

            var dispatchReference = $"EXP-SHP-{shipment.Id}";
            if (await db.InventoryMovements.AnyAsync(x => x.CompanyId == companyId
                && x.ReferenceNumber == dispatchReference, cancellationToken))
            {
                ModelState.AddModelError(string.Empty, "برای این محموله سند خروج انبار قبلاً ثبت شده است؛ ثبت مجدد مجاز نیست.");
                await tx.RollbackAsync(cancellationToken);
                await LoadAsync(companyId, cancellationToken);
                return Page();
            }

            foreach (var line in shipment.Lines)
            {
                var lot = await db.InventoryLots.FirstOrDefaultAsync(x => x.CompanyId == companyId
                    && x.Id == line.InventoryLotId && x.InventoryItemId == line.InventoryItemId
                    && x.QualityStatus == InventoryLotQualityStatus.Released, cancellationToken);
                if (lot is null)
                {
                    ModelState.AddModelError(string.Empty, "لات یکی از ردیف‌ها آزاد نیست یا به کالای همان ردیف تعلق ندارد.");
                    await tx.RollbackAsync(cancellationToken);
                    await LoadAsync(companyId, cancellationToken);
                    return Page();
                }

                var inbound = await db.InventoryMovements.Where(x => x.CompanyId == companyId
                        && x.InventoryItemId == line.InventoryItemId && x.InventoryLotId == line.InventoryLotId
                        && x.WarehouseLocationId == locationId
                        && (x.Type == InventoryMovementType.Receipt || x.Type == InventoryMovementType.AdjustmentIncrease))
                    .SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0m;
                var outbound = await db.InventoryMovements.Where(x => x.CompanyId == companyId
                        && x.InventoryItemId == line.InventoryItemId && x.InventoryLotId == line.InventoryLotId
                        && x.WarehouseLocationId == locationId
                        && (x.Type == InventoryMovementType.Issue || x.Type == InventoryMovementType.AdjustmentDecrease))
                    .SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0m;
                var reserved = await db.InventoryReservations.Where(x => x.CompanyId == companyId
                        && x.InventoryItemId == line.InventoryItemId
                        && x.WarehouseLocationId == locationId
                        && x.Status == InventoryReservationStatus.Active)
                    .SumAsync(x => (decimal?)x.Quantity, cancellationToken) ?? 0m;
                if (inbound - outbound - reserved < line.Quantity)
                {
                    ModelState.AddModelError(string.Empty, $"موجودی آزاد لات {lot.LotCode} پس از کسر رزروهای فعال در محل انتخاب‌شده برای خروج این محموله کافی نیست.");
                    await tx.RollbackAsync(cancellationToken);
                    await LoadAsync(companyId, cancellationToken);
                    return Page();
                }

                db.InventoryMovements.Add(new InventoryMovement
                {
                    CompanyId = companyId,
                    InventoryItemId = line.InventoryItemId!.Value,
                    WarehouseLocationId = locationId,
                    InventoryLotId = line.InventoryLotId,
                    Type = InventoryMovementType.Issue,
                    Quantity = line.Quantity,
                    ReferenceNumber = dispatchReference,
                    Notes = $"خروج قطعی برای محموله صادراتی {shipment.ShipmentNumber}",
                    CreatedByUserId = userId,
                    OccurredAtUtc = now
                });
            }
        }

        shipment.Status = next;
        shipment.UpdatedAtUtc = now;
        if (next == ForeignExportShipmentStatus.InTransit && shipment.ActualDepartureAtUtc is null)
            shipment.ActualDepartureAtUtc = now;
        if (next == ForeignExportShipmentStatus.Delivered)
            shipment.ActualArrivalAtUtc = now;

        db.ForeignExportShipmentStatusEvents.Add(new ForeignExportShipmentStatusEvent
        {
            CompanyId = companyId,
            ShipmentId = shipment.Id,
            FromStatus = current,
            ToStatus = next,
            Note = ShipmentStatusInput.Note,
            ChangedByUserId = userId,
            ChangedAtUtc = now
        });

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return RedirectToPage(new { shipmentStatusChanged = true });
    }

    public async Task<IActionResult> OnPostCreateExchangeCommitmentAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", cancellationToken)
            || !await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        ExchangeCommitmentInput.CommitmentNumber = (ExchangeCommitmentInput.CommitmentNumber ?? "").Trim();
        ExchangeCommitmentInput.CurrencyCode = (ExchangeCommitmentInput.CurrencyCode ?? "").Trim().ToUpperInvariant();
        ExchangeCommitmentInput.ObligationBasis = (ExchangeCommitmentInput.ObligationBasis ?? "").Trim();
        ExchangeCommitmentInput.Notes = (ExchangeCommitmentInput.Notes ?? "").Trim();
        DateOnly? dueDate = null;
        if (!string.IsNullOrWhiteSpace(ExchangeCommitmentInput.DueDateJalali))
        {
            if (!PersianDateParser.TryParseDate(ExchangeCommitmentInput.DueDateJalali, out var parsedDueDate))
                ModelState.AddModelError("ExchangeCommitmentInput.DueDateJalali", "سررسید را با تاریخ شمسی سال/ماه/روز وارد کنید.");
            else
                dueDate = parsedDueDate;
        }

        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var exportOrder = await db.ForeignExportOrders.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ExchangeCommitmentInput.ForeignExportOrderId, cancellationToken);
        if (exportOrder is null)
            return NotFound();
        if (exportOrder.Status is ForeignExportOrderStatus.Cancelled or ForeignExportOrderStatus.Closed)
        {
            ModelState.AddModelError("ExchangeCommitmentInput.ForeignExportOrderId", "برای قرارداد مختومه یا لغوشده، تعهد ارزی جدید ثبت نمی‌شود.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();
        var now = DateTime.UtcNow;
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        if (await db.ForeignExportExchangeCommitments.AnyAsync(x => x.CompanyId == companyId
            && x.CommitmentNumber == ExchangeCommitmentInput.CommitmentNumber, cancellationToken))
        {
            await tx.RollbackAsync(cancellationToken);
            ModelState.AddModelError("ExchangeCommitmentInput.CommitmentNumber", "شماره تعهد ارزی در شرکت فعال تکراری است.");
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }
        var commitment = new ForeignExportExchangeCommitment
        {
            CompanyId = companyId,
            ForeignExportOrderId = exportOrder.Id,
            CommitmentNumber = ExchangeCommitmentInput.CommitmentNumber,
            CurrencyCode = ExchangeCommitmentInput.CurrencyCode,
            RequiredAmount = ExchangeCommitmentInput.RequiredAmount,
            DueDate = dueDate,
            ObligationBasis = ExchangeCommitmentInput.ObligationBasis,
            ObligationPercent = ExchangeCommitmentInput.ObligationPercent,
            Status = ForeignExportExchangeCommitmentStatus.Active,
            Notes = ExchangeCommitmentInput.Notes,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        };
        db.ForeignExportExchangeCommitments.Add(commitment);
        await db.SaveChangesAsync(cancellationToken);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = "ForeignExportExchangeCommitment",
            EntityId = commitment.Id.ToString(),
            ActionKey = "Created",
            NewValue = $"Commitment={commitment.CommitmentNumber};Currency={commitment.CurrencyCode};Amount={commitment.RequiredAmount}",
            UserId = userId,
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return RedirectToPage(new { exchangeCommitmentCreated = true });
    }

    public async Task<IActionResult> OnPostAllocateExchangeReceiptAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        ExchangeReceiptInput.Notes = (ExchangeReceiptInput.Notes ?? "").Trim();
        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var commitment = await db.ForeignExportExchangeCommitments
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ExchangeReceiptInput.CommitmentId, cancellationToken);
        var receipt = await db.FinancePaymentDocuments
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ExchangeReceiptInput.ReceiptDocumentId, cancellationToken);
        if (commitment is null || receipt is null)
            return NotFound();
        if (commitment.Status != ForeignExportExchangeCommitmentStatus.Active
            || !receipt.IsReceipt || receipt.Status != FinancePaymentStatus.Settled
            || !string.Equals(receipt.CurrencyCode, commitment.CurrencyCode, StringComparison.OrdinalIgnoreCase))
        {
            ModelState.AddModelError(string.Empty, "فقط سند دریافت تسویه‌شده با ارز یکسان و تعهد فعال قابل تخصیص است.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }
        if (ExchangeReceiptInput.BankFeeAmount > ExchangeReceiptInput.AllocatedAmount)
        {
            ModelState.AddModelError("ExchangeReceiptInput.BankFeeAmount", "کارمزد بانکی نمی‌تواند از مبلغ تخصیص‌یافته بیشتر باشد.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var receiptAllocationIds = await db.ForeignExportExchangeAllocations
            .Where(x => x.CompanyId == companyId && x.ReceiptDocumentId == receipt.Id)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        var receiptAllocatedGross = await db.ForeignExportExchangeAllocations.Where(x => x.CompanyId == companyId
                && x.ReceiptDocumentId == receipt.Id)
            .SumAsync(x => (decimal?)x.AllocatedAmount, cancellationToken) ?? 0m;
        var receiptReversed = receiptAllocationIds.Count == 0 ? 0m :
            await db.ForeignExportExchangeAllocationReversals.Where(x => x.CompanyId == companyId
                    && receiptAllocationIds.Contains(x.AllocationId))
                .SumAsync(x => (decimal?)x.ReversedAmount, cancellationToken) ?? 0m;
        var receiptAllocated = ForeignExportExchangeCalculator.NetAllocated(receiptAllocatedGross, receiptReversed);
        if (ForeignExportExchangeCalculator.Remaining(receipt.Amount, receiptAllocatedGross, receiptReversed) < ExchangeReceiptInput.AllocatedAmount)
        {
            ModelState.AddModelError(string.Empty, "مبلغ تخصیص از مانده سند دریافت بیشتر است.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var commitmentAllocationIds = await db.ForeignExportExchangeAllocations
            .Where(x => x.CompanyId == companyId && x.CommitmentId == commitment.Id)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        var commitmentCollectedGross = await db.ForeignExportExchangeAllocations.Where(x => x.CompanyId == companyId
                && x.CommitmentId == commitment.Id)
            .SumAsync(x => (decimal?)x.AllocatedAmount, cancellationToken) ?? 0m;
        var commitmentReversed = commitmentAllocationIds.Count == 0 ? 0m :
            await db.ForeignExportExchangeAllocationReversals.Where(x => x.CompanyId == companyId
                    && commitmentAllocationIds.Contains(x.AllocationId))
                .SumAsync(x => (decimal?)x.ReversedAmount, cancellationToken) ?? 0m;
        var commitmentCollected = ForeignExportExchangeCalculator.NetAllocated(commitmentCollectedGross, commitmentReversed);
        if (ForeignExportExchangeCalculator.Remaining(commitment.RequiredAmount, commitmentCollectedGross, commitmentReversed) < ExchangeReceiptInput.AllocatedAmount)
        {
            ModelState.AddModelError(string.Empty, "مبلغ تخصیص از مانده تعهد ارزی بیشتر است.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var exchangeRate = await db.FinanceExchangeRates
            .Where(x => x.CompanyId == companyId && x.CurrencyCode == commitment.CurrencyCode
                && x.IsApproved && x.EffectiveDate <= receipt.DocumentDate)
            .OrderByDescending(x => x.EffectiveDate)
            .FirstOrDefaultAsync(cancellationToken);
        if (exchangeRate is null)
        {
            ModelState.AddModelError(string.Empty, "برای تاریخ سند دریافت، نرخ مصوب و معتبر این ارز ثبت نشده است؛ نرخ فرضی پذیرفته نمی‌شود.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();
        var now = DateTime.UtcNow;
        var allocation = new ForeignExportExchangeAllocation
        {
            CompanyId = companyId,
            CommitmentId = commitment.Id,
            ReceiptDocumentId = receipt.Id,
            ExchangeRateId = exchangeRate.Id,
            AllocatedAmount = ExchangeReceiptInput.AllocatedAmount,
            BankFeeAmount = ExchangeReceiptInput.BankFeeAmount,
            RateToBaseSnapshot = exchangeRate.RateToBase,
            BaseAmountSnapshot = ForeignExportExchangeCalculator.BaseAmount(ExchangeReceiptInput.AllocatedAmount, exchangeRate.RateToBase),
            Notes = ExchangeReceiptInput.Notes,
            CreatedByUserId = userId,
            AllocatedAtUtc = now
        };
        db.ForeignExportExchangeAllocations.Add(allocation);
        if (commitmentCollected + ExchangeReceiptInput.AllocatedAmount >= commitment.RequiredAmount)
        {
            commitment.Status = ForeignExportExchangeCommitmentStatus.Fulfilled;
            commitment.UpdatedAtUtc = now;
        }
        await db.SaveChangesAsync(cancellationToken);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = "ForeignExportExchangeAllocation",
            EntityId = allocation.Id.ToString(),
            ActionKey = "Allocated",
            NewValue = $"Commitment={commitment.CommitmentNumber};Receipt={receipt.DocumentNumber};Amount={ExchangeReceiptInput.AllocatedAmount};BankFee={ExchangeReceiptInput.BankFeeAmount};Rate={exchangeRate.RateToBase}",
            UserId = userId,
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return RedirectToPage(new { exchangeReceiptAllocated = true });
    }

    public async Task<IActionResult> OnPostReverseExchangeAllocationAsync(CancellationToken cancellationToken)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", cancellationToken))
            return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0)
            return RedirectToPage("/Companies/Select");

        ExchangeReversalInput.Reason = (ExchangeReversalInput.Reason ?? "").Trim();
        RemoveModelStatePrefix("Input");
        RemoveModelStatePrefix("CustomsInput");
        RemoveModelStatePrefix("StatusInput");
        RemoveModelStatePrefix("ShipmentInput");
        RemoveModelStatePrefix("ShipmentStatusInput");
        RemoveModelStatePrefix("ExchangeCommitmentInput");
        RemoveModelStatePrefix("ExchangeReceiptInput");
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId))
            return Challenge();

        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, cancellationToken);
        var allocation = await db.ForeignExportExchangeAllocations
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == ExchangeReversalInput.AllocationId, cancellationToken);
        if (allocation is null)
            return NotFound();

        var commitment = await db.ForeignExportExchangeCommitments
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == allocation.CommitmentId, cancellationToken);
        if (commitment is null)
            return NotFound();
        if (commitment.Status is ForeignExportExchangeCommitmentStatus.Draft or ForeignExportExchangeCommitmentStatus.Cancelled)
        {
            ModelState.AddModelError(string.Empty, "برای تعهد پیش‌نویس یا لغوشده امکان اصلاح تخصیص وجود ندارد.");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var previouslyReversed = await db.ForeignExportExchangeAllocationReversals
            .Where(x => x.CompanyId == companyId && x.AllocationId == allocation.Id)
            .SumAsync(x => (decimal?)x.ReversedAmount, cancellationToken) ?? 0m;
        var reversibleAmount = ForeignExportExchangeCalculator.Reversible(allocation.AllocatedAmount, previouslyReversed);
        if (ExchangeReversalInput.ReversedAmount > reversibleAmount)
        {
            ModelState.AddModelError("ExchangeReversalInput.ReversedAmount",
                $"مبلغ برگشت از مانده قابل برگشت بیشتر است ({reversibleAmount:N4}).");
            await tx.RollbackAsync(cancellationToken);
            await LoadAsync(companyId, cancellationToken);
            return Page();
        }

        var commitmentAllocationIds = await db.ForeignExportExchangeAllocations
            .Where(x => x.CompanyId == companyId && x.CommitmentId == commitment.Id)
            .Select(x => x.Id).ToListAsync(cancellationToken);
        var allocatedGross = await db.ForeignExportExchangeAllocations
            .Where(x => x.CompanyId == companyId && x.CommitmentId == commitment.Id)
            .SumAsync(x => (decimal?)x.AllocatedAmount, cancellationToken) ?? 0m;
        var reversedGross = commitmentAllocationIds.Count == 0 ? 0m :
            await db.ForeignExportExchangeAllocationReversals
                .Where(x => x.CompanyId == companyId && commitmentAllocationIds.Contains(x.AllocationId))
                .SumAsync(x => (decimal?)x.ReversedAmount, cancellationToken) ?? 0m;
        var netCollectedAfterReversal = ForeignExportExchangeCalculator.NetAllocated(allocatedGross, reversedGross + ExchangeReversalInput.ReversedAmount);
        var now = DateTime.UtcNow;
        if (netCollectedAfterReversal < commitment.RequiredAmount
            && commitment.Status == ForeignExportExchangeCommitmentStatus.Fulfilled)
        {
            commitment.Status = ForeignExportExchangeCommitmentStatus.Active;
            commitment.UpdatedAtUtc = now;
        }
        else if (netCollectedAfterReversal >= commitment.RequiredAmount
            && commitment.Status == ForeignExportExchangeCommitmentStatus.Active)
        {
            commitment.Status = ForeignExportExchangeCommitmentStatus.Fulfilled;
            commitment.UpdatedAtUtc = now;
        }

        var reversal = new ForeignExportExchangeAllocationReversal
        {
            CompanyId = companyId,
            AllocationId = allocation.Id,
            ReversedAmount = ExchangeReversalInput.ReversedAmount,
            Reason = ExchangeReversalInput.Reason,
            CreatedByUserId = userId,
            ReversedAtUtc = now
        };
        db.ForeignExportExchangeAllocationReversals.Add(reversal);
        await db.SaveChangesAsync(cancellationToken);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = nameof(ForeignExportExchangeAllocationReversal),
            EntityId = reversal.Id.ToString(),
            ActionKey = "Reversed",
            NewValue = $"Allocation={allocation.Id};Commitment={commitment.CommitmentNumber};Amount={reversal.ReversedAmount};Reason={reversal.Reason}",
            UserId = userId,
            OccurredAtUtc = now
        });
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return RedirectToPage(new { exchangeReceiptReversed = true });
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
                x.ForeignExportOrderId,
                x.Status
            })
            .ToListAsync(cancellationToken);
        CustomsDeclarations = customsRows.Select(x => new CustomsDeclarationListItem(
            x.Id,
            x.DeclarationNumber,
            x.CustomsSerialNumber ?? "",
            x.HsCode,
            x.GoodsDescription,
            x.ForeignExportOrderId,
            x.ContractNumber,
            x.Status,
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
            x.Status,
            GetStatusTitle(x.Status))).ToArray();

        AvailableShipmentOrders = exportOrders
            .Select(x => new SelectListItem(x.ExportContractNumber, x.Id.ToString())).ToArray();

        var customsOptions = await db.ForeignCustomsDeclarations.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new { x.Id, x.DeclarationNumber, x.ForeignExportOrderId, x.Status })
            .ToListAsync(cancellationToken);
        AvailableShipmentCustoms = customsOptions
            .Where(x => x.Status != ForeignCustomsDeclarationStatus.Cancelled)
            .Select(x => new SelectListItem($"{x.DeclarationNumber} - {exportOrders.FirstOrDefault(o => o.Id == x.ForeignExportOrderId)?.ExportContractNumber}", x.Id.ToString()))
            .ToArray();

        var lineOptions = await (from line in db.SalesOrderLines.AsNoTracking()
            join sales in db.SalesOrders.AsNoTracking()
                on new { line.CompanyId, line.SalesOrderId } equals new { sales.CompanyId, SalesOrderId = sales.Id }
            where line.CompanyId == companyId
            orderby sales.OrderNumber, line.LineNumber
            select new { line.Id, line.ProductCode, line.ProductNameSnapshot, SalesOrder = sales.OrderNumber })
            .ToListAsync(cancellationToken);
        AvailableShipmentLines = lineOptions.Select(x => new SelectListItem(
            $"{x.SalesOrder} / {x.ProductCode} - {x.ProductNameSnapshot}", x.Id.ToString())).ToArray();

        var lotOptions = await (from lot in db.InventoryLots.AsNoTracking()
            join item in db.InventoryItems.AsNoTracking()
                on new { lot.CompanyId, lot.InventoryItemId } equals new { item.CompanyId, InventoryItemId = item.Id }
            where lot.CompanyId == companyId && lot.QualityStatus == InventoryLotQualityStatus.Released
            orderby lot.ReceivedAtUtc descending
            select new { lot.Id, lot.LotCode, item.Sku, item.Name })
            .Take(500).ToListAsync(cancellationToken);
        AvailableReleasedLots = lotOptions.Select(x => new SelectListItem(
            $"{x.Sku} - {x.Name} / {x.LotCode}", x.Id.ToString())).ToArray();

        var warehouseLocations = await db.WarehouseLocations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Name, x.Code })
            .ToListAsync(cancellationToken);
        AvailableShipmentLocations = warehouseLocations
            .Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();

        var shipmentRows = await (from shipment in db.ForeignExportShipments.AsNoTracking()
            join export in db.ForeignExportOrders.AsNoTracking()
                on new { shipment.CompanyId, shipment.ForeignExportOrderId } equals new { export.CompanyId, ForeignExportOrderId = export.Id }
            join customs in db.ForeignCustomsDeclarations.AsNoTracking()
                on new { shipment.CompanyId, shipment.ForeignCustomsDeclarationId } equals new { customs.CompanyId, ForeignCustomsDeclarationId = customs.Id }
            join shipmentLine in db.ForeignExportShipmentLines.AsNoTracking()
                on new { shipment.CompanyId, ShipmentId = shipment.Id } equals new { shipmentLine.CompanyId, shipmentLine.ShipmentId }
            orderby shipment.CreatedAtUtc descending
            select new { shipment.Id, shipment.ShipmentNumber, Contract = export.ExportContractNumber, Declaration = customs.DeclarationNumber,
                shipment.TransportMode, shipment.CarrierName, shipment.BillOfLadingNumber, shipment.ContainerNumber,
                shipment.Status, shipment.PlannedDepartureAtUtc, shipment.EstimatedArrivalAtUtc, shipmentLine.ProductNameSnapshot, shipmentLine.Quantity, shipmentLine.Unit, shipmentLine.PackageCount })
            .Take(200).ToListAsync(cancellationToken);
        Shipments = shipmentRows.Select(x => new ForeignExportShipmentListItem(
            x.Id, x.ShipmentNumber, x.Contract, x.Declaration, GetTransportModeTitle(x.TransportMode), x.CarrierName,
            x.BillOfLadingNumber, x.ContainerNumber, x.ProductNameSnapshot, x.Quantity, x.Unit, x.PackageCount,
            x.Status, GetShipmentStatusTitle(x.Status), x.PlannedDepartureAtUtc, x.EstimatedArrivalAtUtc)).ToArray();

        var shipmentEvents = await db.ForeignExportShipmentStatusEvents.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .Join(db.ForeignExportShipments.AsNoTracking(),
                e => new { e.CompanyId, ShipmentId = e.ShipmentId },
                s => new { s.CompanyId, ShipmentId = s.Id },
                (e, s) => new { s.ShipmentNumber, e.FromStatus, e.ToStatus, e.Note, e.ChangedAtUtc })
            .OrderByDescending(x => x.ChangedAtUtc)
            .Take(50)
            .ToListAsync(cancellationToken);
        ShipmentStatusHistory = shipmentEvents.Select(x => new ShipmentStatusEventListItem(
            x.ShipmentNumber, GetShipmentStatusTitle(x.FromStatus), GetShipmentStatusTitle(x.ToStatus), x.Note, x.ChangedAtUtc)).ToArray();

        var statusEvents = await db.ForeignCustomsStatusEvents
            .AsNoTracking()
            .OrderByDescending(x => x.ChangedAtUtc)
            .Take(50)
            .Select(x => new { x.Declaration!.DeclarationNumber, x.FromStatus, x.ToStatus, x.Note, x.ChangedAtUtc })
            .ToListAsync(cancellationToken);
        CustomsStatusHistory = statusEvents.Select(x => new CustomsStatusEventListItem(
            x.DeclarationNumber, GetCustomsStatusTitle(x.FromStatus), GetCustomsStatusTitle(x.ToStatus), x.Note, x.ChangedAtUtc)).ToArray();

        var commitmentRows = await (from commitment in db.ForeignExportExchangeCommitments.AsNoTracking()
            join export in db.ForeignExportOrders.AsNoTracking()
                on new { commitment.CompanyId, ForeignExportOrderId = commitment.ForeignExportOrderId } equals new { export.CompanyId, ForeignExportOrderId = export.Id }
            join allocation in db.ForeignExportExchangeAllocations.AsNoTracking()
                on new { commitment.CompanyId, CommitmentId = commitment.Id } equals new { allocation.CompanyId, allocation.CommitmentId } into allocations
            orderby commitment.CreatedAtUtc descending
            select new { commitment.Id, commitment.CommitmentNumber, Contract = export.ExportContractNumber,
                commitment.CurrencyCode, commitment.RequiredAmount, commitment.DueDate, commitment.Status,
                CollectedGross = allocations.Sum(a => (decimal?)a.AllocatedAmount) ?? 0m })
            .Take(200).ToListAsync(cancellationToken);
        var commitmentIds = commitmentRows.Select(x => x.Id).ToArray();
        var reversalsByCommitment = await (from reversal in db.ForeignExportExchangeAllocationReversals.AsNoTracking()
            join allocation in db.ForeignExportExchangeAllocations.AsNoTracking()
                on new { reversal.CompanyId, reversal.AllocationId } equals new { allocation.CompanyId, AllocationId = allocation.Id }
            where reversal.CompanyId == companyId && commitmentIds.Contains(allocation.CommitmentId)
            group reversal by allocation.CommitmentId into grouped
            select new { CommitmentId = grouped.Key, Reversed = grouped.Sum(x => x.ReversedAmount) })
            .ToDictionaryAsync(x => x.CommitmentId, x => x.Reversed, cancellationToken);
        var commitmentNetRows = commitmentRows.Select(x => new
        {
            x.Id, x.CommitmentNumber, x.Contract, x.CurrencyCode, x.RequiredAmount, x.DueDate, x.Status,
            Collected = x.CollectedGross - reversalsByCommitment.GetValueOrDefault(x.Id)
        }).ToArray();
        ExchangeCommitments = commitmentNetRows.Select(x => new ForeignExportExchangeCommitmentListItem(
            x.Id, x.CommitmentNumber, x.Contract, x.CurrencyCode, x.RequiredAmount, x.Collected,
            x.RequiredAmount - x.Collected, x.DueDate, x.Status)).ToArray();

        var settledReceipts = await db.FinancePaymentDocuments.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsReceipt && x.Status == FinancePaymentStatus.Settled)
            .OrderByDescending(x => x.DocumentDate)
            .Select(x => new { x.Id, x.DocumentNumber, x.CurrencyCode, x.Amount, x.DocumentDate })
            .Take(300).ToListAsync(cancellationToken);
        var receiptGross = await db.ForeignExportExchangeAllocations.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .GroupBy(x => x.ReceiptDocumentId)
            .Select(g => new { ReceiptDocumentId = g.Key, Allocated = g.Sum(x => x.AllocatedAmount) })
            .ToDictionaryAsync(x => x.ReceiptDocumentId, x => x.Allocated, cancellationToken);
        var reversalsByReceipt = await (from reversal in db.ForeignExportExchangeAllocationReversals.AsNoTracking()
            join allocation in db.ForeignExportExchangeAllocations.AsNoTracking()
                on new { reversal.CompanyId, reversal.AllocationId } equals new { allocation.CompanyId, AllocationId = allocation.Id }
            where reversal.CompanyId == companyId
            group reversal by allocation.ReceiptDocumentId into grouped
            select new { ReceiptDocumentId = grouped.Key, Reversed = grouped.Sum(x => x.ReversedAmount) })
            .ToDictionaryAsync(x => x.ReceiptDocumentId, x => x.Reversed, cancellationToken);
        var receiptUsed = receiptGross.ToDictionary(x => x.Key,
            x => x.Value - reversalsByReceipt.GetValueOrDefault(x.Key));
        AvailableSettledExportReceipts = settledReceipts
            .Where(x => receiptUsed.GetValueOrDefault(x.Id) < x.Amount)
            .Select(x => new SelectListItem($"{x.DocumentNumber} | {x.CurrencyCode} | مانده {(x.Amount - receiptUsed.GetValueOrDefault(x.Id)):N2}", x.Id.ToString()))
            .ToArray();
        AvailableExchangeCommitmentOrders = AvailableExportOrders;
        AvailableActiveExchangeCommitments = commitmentNetRows
            .Where(x => x.Status == ForeignExportExchangeCommitmentStatus.Active && x.RequiredAmount > x.Collected)
            .Select(x => new SelectListItem($"{x.CommitmentNumber} | {x.CurrencyCode} | مانده {(x.RequiredAmount - x.Collected):N2}", x.Id.ToString()))
            .ToArray();

        var allocationRows = await (from allocation in db.ForeignExportExchangeAllocations.AsNoTracking()
            join commitment in db.ForeignExportExchangeCommitments.AsNoTracking()
                on new { allocation.CompanyId, CommitmentId = allocation.CommitmentId } equals new { commitment.CompanyId, CommitmentId = commitment.Id }
            join receipt in db.FinancePaymentDocuments.AsNoTracking()
                on new { allocation.CompanyId, ReceiptDocumentId = allocation.ReceiptDocumentId } equals new { receipt.CompanyId, ReceiptDocumentId = receipt.Id }
            orderby allocation.AllocatedAtUtc descending
            select new { allocation.Id, commitment.CommitmentNumber, Receipt = receipt.DocumentNumber, allocation.AllocatedAmount,
                commitment.CurrencyCode, allocation.BankFeeAmount, allocation.RateToBaseSnapshot, allocation.BaseAmountSnapshot, allocation.AllocatedAtUtc })
            .Take(200).ToListAsync(cancellationToken);
        var allocationIds = allocationRows.Select(x => x.Id).ToArray();
        var reversalsByAllocation = await db.ForeignExportExchangeAllocationReversals.AsNoTracking()
            .Where(x => x.CompanyId == companyId && allocationIds.Contains(x.AllocationId))
            .GroupBy(x => x.AllocationId)
            .Select(g => new { AllocationId = g.Key, Reversed = g.Sum(x => x.ReversedAmount) })
            .ToDictionaryAsync(x => x.AllocationId, x => x.Reversed, cancellationToken);
        ExchangeAllocations = allocationRows.Select(x => new ForeignExportExchangeAllocationListItem(
            x.Id, x.CommitmentNumber, x.Receipt, x.AllocatedAmount, reversalsByAllocation.GetValueOrDefault(x.Id),
            x.AllocatedAmount - reversalsByAllocation.GetValueOrDefault(x.Id), x.CurrencyCode, x.BankFeeAmount,
            x.RateToBaseSnapshot, x.BaseAmountSnapshot, x.AllocatedAtUtc)).ToArray();

        Notice = Request.Query.ContainsKey("exchangeReceiptReversed")
            ? "برگشت تخصیص ثبت شد؛ مانده تعهد و سند دریافت دوباره محاسبه شد."
            : Request.Query.ContainsKey("exchangeCommitmentCreated")
            ? "تعهد ارزی صادرات ثبت شد."
            : Request.Query.ContainsKey("exchangeReceiptAllocated")
            ? "دریافت تسویه‌شده به تعهد ارزی تخصیص یافت و نرخ مصوب آن ذخیره شد."
            : Request.Query.ContainsKey("shipmentCreated")
            ? "محموله صادراتی با موفقیت ثبت شد."
            : Request.Query.ContainsKey("shipmentStatusChanged")
            ? "وضعیت محموله ثبت شد؛ در مرحله ارسال، سند خروج انبار نیز به‌صورت اتمیک ثبت شده است."
            : Request.Query.ContainsKey("statusChanged")
            ? "وضعیت پرونده گمرکی تغییر کرد و در سوابق ثبت شد."
            : Request.Query.ContainsKey("customsCreated")
                ? "پرونده گمرکی با موفقیت ثبت شد."
                : Request.Query.ContainsKey("created") ? "قرارداد صادراتی با موفقیت ثبت شد." : null;
        var todayTehran = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(3.5));
        Intelligence = ForeignTradeIntelligenceService.Analyze(Orders, CustomsDeclarations, Shipments, ExchangeCommitments, todayTehran);
    }

    private static string GetTransportModeTitle(ForeignExportTransportMode mode) => mode switch
    {
        ForeignExportTransportMode.Sea => "دریایی",
        ForeignExportTransportMode.Air => "هوایی",
        ForeignExportTransportMode.Road => "زمینی",
        ForeignExportTransportMode.Rail => "ریلی",
        ForeignExportTransportMode.Multimodal => "ترکیبی",
        _ => "نامشخص"
    };

    private static string GetShipmentStatusTitle(ForeignExportShipmentStatus status) => status switch
    {
        ForeignExportShipmentStatus.Draft => "پیش‌نویس",
        ForeignExportShipmentStatus.Booked => "رزروشده",
        ForeignExportShipmentStatus.CustomsCleared => "ترخیص‌شده",
        ForeignExportShipmentStatus.Dispatched => "ارسال‌شده",
        ForeignExportShipmentStatus.InTransit => "در مسیر",
        ForeignExportShipmentStatus.Delivered => "تحویل‌شده",
        ForeignExportShipmentStatus.Cancelled => "لغوشده",
        _ => "نامشخص"
    };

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

public sealed record ForeignExportShipmentListItem(
    int Id, string ShipmentNumber, string ContractNumber, string DeclarationNumber, string TransportModeTitle,
    string CarrierName, string BillOfLadingNumber, string ContainerNumber, string ProductName,
    decimal Quantity, string Unit, int PackageCount, ForeignExportShipmentStatus Status, string StatusTitle,
    DateTime? PlannedDepartureAtUtc = null, DateTime? EstimatedArrivalAtUtc = null);

public sealed record ForeignExportExchangeCommitmentListItem(
    int Id, string CommitmentNumber, string ContractNumber, string CurrencyCode,
    decimal RequiredAmount, decimal CollectedAmount, decimal RemainingAmount, DateOnly? DueDate,
    ForeignExportExchangeCommitmentStatus Status);

public sealed record ForeignExportExchangeAllocationListItem(
    int Id, string CommitmentNumber, string ReceiptNumber, decimal AllocatedAmount, decimal ReversedAmount,
    decimal NetAllocatedAmount, string CurrencyCode, decimal BankFeeAmount, decimal RateToBase, decimal BaseAmount, DateTime AllocatedAtUtc);

public sealed record ShipmentStatusEventListItem(
    string ShipmentNumber, string FromStatusTitle, string ToStatusTitle, string Note, DateTime ChangedAtUtc);

public sealed record CustomsDeclarationListItem(
    int Id,
    string DeclarationNumber,
    string CustomsSerialNumber,
    string HsCode,
    string GoodsDescription,
    int ForeignExportOrderId,
    string ContractNumber,
    ForeignCustomsDeclarationStatus Status,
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
    ForeignExportOrderStatus Status,
    string StatusTitle);
