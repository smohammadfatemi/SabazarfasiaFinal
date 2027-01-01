using System.ComponentModel.DataAnnotations;
using System.Globalization;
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
public sealed class CostsModel(PortalDbContext db, ICompanyScope companyScope,
    MenuPermissionService menuPermissions, IConfiguration configuration) : PageModel
{
    [BindProperty] public CostInput Input { get; set; } = new();
    public string BaseCurrencyCode { get; private set; } = "IRR";
    public IReadOnlyList<SelectListItem> Orders { get; private set; } = [];
    public IReadOnlyList<ShipmentOption> Shipments { get; private set; } = [];
    public IReadOnlyList<CostRow> Costs { get; private set; } = [];
    public decimal ApprovedTotalBase { get; private set; }
    public int DraftCount { get; private set; }
    public int TotalCount { get; private set; }
    public bool CanApprove { get; private set; }
    public bool CanCreate { get; private set; }

    public sealed class CostInput
    {
        [Range(1, int.MaxValue)] public int ForeignExportOrderId { get; set; }
        public int? ShipmentId { get; set; }
        [EnumDataType(typeof(ForeignExportCostCategory))] public ForeignExportCostCategory Category { get; set; }
        [Required, StringLength(240)] public string Description { get; set; } = "";
        [StringLength(160)] public string VendorName { get; set; } = "";
        [StringLength(80)] public string InvoiceReference { get; set; } = "";
        [Required, StringLength(10)] public string ExpenseDateJalali { get; set; } = PersianDateFormatter.Today;
        public DateOnly ExpenseDate { get; set; }
        [Range(typeof(decimal), "0.0001", "999999999999", ParseLimitsInInvariantCulture = true)] public decimal Amount { get; set; }
        [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "IRR";
    }

    public sealed record ShipmentOption(int Id, int ExportOrderId, string Number);
    public sealed record CostRow(int Number, int Id, string ContractNumber, string ShipmentNumber,
        string CategoryLabel, string Description, string VendorName, string InvoiceReference,
        DateOnly ExpenseDate, decimal Amount, string CurrencyCode, decimal RateToBase,
        decimal BaseAmount, ForeignExportCostStatus Status, string StatusLabel, string VoidReason, bool HasEvidence);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        CanCreate = await menuPermissions.CanAccessAsync(User, "Sales", ct);
        CanApprove = await menuPermissions.CanAccessAsync(User, "Finance", ct);
        if (!CanCreate && !CanApprove) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        BaseCurrencyCode = GetBaseCurrency();
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        BaseCurrencyCode = GetBaseCurrency();
        Input.Description = (Input.Description ?? "").Trim();
        Input.VendorName = (Input.VendorName ?? "").Trim();
        Input.InvoiceReference = (Input.InvoiceReference ?? "").Trim();
        Input.CurrencyCode = (Input.CurrencyCode ?? "").Trim().ToUpperInvariant();
        if (!PersianDateParser.TryParseDate(Input.ExpenseDateJalali, out var parsedExpenseDate))
            ModelState.AddModelError(nameof(Input.ExpenseDateJalali), "\\u062a\\u0627\\u0631\\u06cc\\u062e \\u0631\\u0627 \\u0628\\u0647 \\u0635\\u0648\\u0631\\u062a \\u0634\\u0645\\u0633\\u06cc \\u0648 \\u0628\\u0647 \\u0641\\u0631\\u0645\\u062a \\u0633\\u0627\\u0644/\\u0645\\u0627\\u0647/\\u0631\\u0648\\u0632 \\u0648\\u0627\\u0631\\u062f \\u06a9\\u0646\\u06cc\\u062f.");
        else Input.ExpenseDate = parsedExpenseDate;

        var order = await db.ForeignExportOrders.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == Input.ForeignExportOrderId, ct);
        if (order is null) ModelState.AddModelError(nameof(Input.ForeignExportOrderId), "\u0642\u0631\u0627\u0631\u062f\u0627\u062f \u0635\u0627\u062f\u0631\u0627\u062a\u06cc \u0645\u0639\u062a\u0628\u0631 \u0646\u06cc\u0633\u062a.");

        if (Input.ShipmentId.HasValue &&
            !await db.ForeignExportShipments.AnyAsync(x => x.CompanyId == companyId &&
                x.Id == Input.ShipmentId.Value && x.ForeignExportOrderId == Input.ForeignExportOrderId, ct))
            ModelState.AddModelError(nameof(Input.ShipmentId), "\u0645\u062d\u0645\u0648\u0644\u0647 \u0628\u0647 \u0627\u06cc\u0646 \u0642\u0631\u0627\u0631\u062f\u0627\u062f \u0645\u062a\u0639\u0644\u0642 \u0646\u06cc\u0633\u062a.");

        if (!Enum.IsDefined(Input.Category))
            ModelState.AddModelError(nameof(Input.Category), "\u0646\u0648\u0639 \u0647\u0632\u06cc\u0646\u0647 \u0645\u0639\u062a\u0628\u0631 \u0646\u06cc\u0633\u062a.");
        if (Input.CurrencyCode.Length != 3 || !Input.CurrencyCode.All(char.IsLetter))
            ModelState.AddModelError(nameof(Input.CurrencyCode), "\u06a9\u062f \u0627\u0631\u0632 \u0628\u0627\u06cc\u062f \u0633\u0647 \u062d\u0631\u0641 \u0627\u0646\u06af\u0644\u06cc\u0633\u06cc \u0628\u0627\u0634\u062f.");

        decimal? rate = null;
        if (Input.CurrencyCode.Length == 3 && Input.CurrencyCode.All(char.IsLetter))
        {
            if (string.Equals(Input.CurrencyCode, BaseCurrencyCode, StringComparison.OrdinalIgnoreCase))
                rate = 1m;
            else
                rate = await db.FinanceExchangeRates.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.IsApproved &&
                        x.CurrencyCode == Input.CurrencyCode && x.EffectiveDate <= Input.ExpenseDate && x.RateToBase > 0m)
                    .OrderByDescending(x => x.EffectiveDate)
                    .ThenByDescending(x => x.CreatedAtUtc)
                    .Select(x => (decimal?)x.RateToBase)
                    .FirstOrDefaultAsync(ct);
        }
        if (!rate.HasValue)
            ModelState.AddModelError(nameof(Input.CurrencyCode),
                "\u0646\u0631\u062e \u0627\u0631\u0632 \u062a\u0623\u06cc\u06cc\u062f\u0634\u062f\u0647\u200c\u0627\u06cc \u062f\u0631 \u062a\u0627\u0631\u06cc\u062e \u0647\u0632\u06cc\u0646\u0647 \u06cc\u0627\u0641\u062a \u0646\u0634\u062f.");

        decimal? baseAmountSnapshot = null;
        if (rate.HasValue && Input.Amount > 0m)
        {
            baseAmountSnapshot = ForeignExportExchangeCalculator.BaseAmount(Input.Amount, rate.Value);
            if (baseAmountSnapshot <= 0m) ModelState.AddModelError(nameof(Input.Amount), "\\u0645\\u0628\\u0644\\u063a \\u0628\\u0647 \\u0627\\u0631\\u0632 \\u067e\\u0627\\u06cc\\u0647 \\u0628\\u0639\\u062f \\u0627\\u0632 \\u06af\\u0631\\u062f\\u06a9\\u0631\\u062f\\u0646 \\u0635\\u0641\\u0631 \\u0645\\u06cc\\u200c\\u0634\\u0648\\u062f.");
        }
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }

        var cost = new ForeignExportCost
        {
            CompanyId = companyId,
            ForeignExportOrderId = Input.ForeignExportOrderId,
            ShipmentId = Input.ShipmentId,
            Category = Input.Category,
            Description = Input.Description,
            VendorName = Input.VendorName,
            InvoiceReference = Input.InvoiceReference,
            ExpenseDate = Input.ExpenseDate,
            Amount = Input.Amount,
            CurrencyCode = Input.CurrencyCode,
            RateToBaseSnapshot = rate!.Value,
            BaseAmountSnapshot = baseAmountSnapshot!.Value,
            Status = ForeignExportCostStatus.Draft,
            CreatedByUserId = userId,
            CreatedAtUtc = DateTime.UtcNow
        };
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        db.ForeignExportCosts.Add(cost);
        await db.SaveChangesAsync(ct);
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(ForeignExportCost), EntityId = cost.Id.ToString(CultureInfo.InvariantCulture),
            ActionKey = "Created", NewValue = $"{cost.Amount} {cost.CurrencyCode} => {cost.BaseAmountSnapshot} {BaseCurrencyCode}",
            UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveAsync(int id, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        var cost = await db.ForeignExportCosts.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (cost is null) return NotFound();
        var hasEvidence = await db.ForeignTradeDocuments.AnyAsync(document => document.CompanyId == companyId && document.RelatedEntityType == "Cost" && document.RelatedEntityId == cost.Id, ct);
        if (!CanApproveCost(cost.Status, hasEvidence)) return BadRequest("\\u062a\\u0623\\u06cc\\u06cc\\u062f \\u0647\\u0632\\u06cc\\u0646\\u0647 \\u0641\\u0642\\u0637 \\u067e\\u0633 \\u0627\\u0632 \\u062b\\u0628\\u062a \\u0645\\u062f\\u0631\\u06a9 \\u067e\\u0634\\u062a\\u06cc\\u0628\\u0627\\u0646 \\u0645\\u062c\\u0627\\u0632 \\u0627\\u0633\\u062a.");
        cost.Status = ForeignExportCostStatus.Approved;
        cost.ApprovedByUserId = userId;
        cost.ApprovedAtUtc = DateTime.UtcNow;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(ForeignExportCost), EntityId = cost.Id.ToString(CultureInfo.InvariantCulture),
            ActionKey = "Approved", PreviousValue = ForeignExportCostStatus.Draft.ToString(),
            NewValue = ForeignExportCostStatus.Approved.ToString(), UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostVoidAsync(int id, string reason, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return Forbid();
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();
        reason = (reason ?? "").Trim();
        if (reason.Length < 5) return BadRequest("\u062f\u0644\u06cc\u0644 \u0627\u0628\u0637\u0627\u0644 \u0628\u0627\u06cc\u062f \u062d\u062f\u0627\u0642\u0644 \u067e\u0646\u062c \u06a9\u0627\u0631\u0627\u06a9\u062a\u0631 \u0628\u0627\u0634\u062f.");
        var cost = await db.ForeignExportCosts.FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (cost is null) return NotFound();
        if (cost.Status == ForeignExportCostStatus.Voided) return BadRequest();
        var previous = cost.Status;
        cost.Status = ForeignExportCostStatus.Voided;
        cost.VoidedByUserId = userId;
        cost.VoidedAtUtc = DateTime.UtcNow;
        cost.VoidReason = reason;
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(ForeignExportCost), EntityId = cost.Id.ToString(CultureInfo.InvariantCulture),
            ActionKey = "Voided", PreviousValue = previous.ToString(), NewValue = reason,
            UserId = userId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    private string GetBaseCurrency()
    {
        var code = (configuration["Finance:BaseCurrency"] ?? "IRR").Trim().ToUpperInvariant();
        return code.Length == 3 ? code : "IRR";
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        CanCreate = await menuPermissions.CanAccessAsync(User, "Sales", ct);
        CanApprove = await menuPermissions.CanAccessAsync(User, "Finance", ct);
        Orders = await db.ForeignExportOrders.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new SelectListItem(x.ExportContractNumber + " — " + x.DestinationCountry, x.Id.ToString()))
            .ToListAsync(ct);
        Shipments = await db.ForeignExportShipments.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new ShipmentOption(x.Id, x.ForeignExportOrderId, x.ShipmentNumber)).ToListAsync(ct);
        Costs = await (from cost in db.ForeignExportCosts.AsNoTracking()
            join order in db.ForeignExportOrders.AsNoTracking()
                on new { cost.CompanyId, ExportOrderId = cost.ForeignExportOrderId }
                equals new { order.CompanyId, ExportOrderId = order.Id }
            join shipment in db.ForeignExportShipments.AsNoTracking()
                on new { cost.CompanyId, ShipmentId = cost.ShipmentId ?? 0 }
                equals new { shipment.CompanyId, ShipmentId = shipment.Id } into shipmentJoin
            from shipment in shipmentJoin.DefaultIfEmpty()
            where cost.CompanyId == companyId
            orderby cost.ExpenseDate descending, cost.CreatedAtUtc descending
            select new CostRow(0, cost.Id, order.ExportContractNumber,
                shipment == null ? "" : shipment.ShipmentNumber,
                CategoryLabel(cost.Category), cost.Description, cost.VendorName, cost.InvoiceReference,
                cost.ExpenseDate, cost.Amount, cost.CurrencyCode, cost.RateToBaseSnapshot,
                cost.BaseAmountSnapshot, cost.Status, StatusLabel(cost.Status), cost.VoidReason,
                db.ForeignTradeDocuments.Any(document => document.CompanyId == cost.CompanyId && document.RelatedEntityType == "Cost" && document.RelatedEntityId == cost.Id)))
            .Take(500).ToListAsync(ct);
        Costs = Costs.Select((x, i) => x with { Number = i + 1 }).ToList();
        ApprovedTotalBase = await db.ForeignExportCosts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == ForeignExportCostStatus.Approved)
            .SumAsync(x => (decimal?)x.BaseAmountSnapshot, ct) ?? 0m;
        DraftCount = await db.ForeignExportCosts.AsNoTracking()
            .CountAsync(x => x.CompanyId == companyId && x.Status == ForeignExportCostStatus.Draft, ct);
        TotalCount = await db.ForeignExportCosts.AsNoTracking()
            .CountAsync(x => x.CompanyId == companyId, ct);
    }

    public static bool CanApproveCost(ForeignExportCostStatus status, bool hasEvidence) =>
        status == ForeignExportCostStatus.Draft && hasEvidence;

    public static string CategoryLabel(ForeignExportCostCategory category) => category switch
    {
        ForeignExportCostCategory.CustomsDuty => "\u062d\u0642\u0648\u0642 \u06af\u0645\u0631\u06a9\u06cc",
        ForeignExportCostCategory.Clearance => "\u062a\u0631\u062e\u06cc\u0635",
        ForeignExportCostCategory.Commission => "\u06a9\u0645\u06cc\u0633\u06cc\u0648\u0646",
        ForeignExportCostCategory.Inspection => "\u0628\u0627\u0632\u0631\u0633\u06cc",
        ForeignExportCostCategory.PortCharges => "\u0647\u0632\u06cc\u0646\u0647 \u0628\u0646\u062f\u0631\u06cc",
        ForeignExportCostCategory.StorageDemurrage => "\u0627\u0646\u0628\u0627\u0631\u062f\u0627\u0631\u06cc \u0648 \u062a\u0648\u0642\u0641",
        ForeignExportCostCategory.BankCharges => "\u0633\u0627\u06cc\u0631 \u06a9\u0627\u0631\u0645\u0632\u062f\u0647\u0627\u06cc \u0628\u0627\u0646\u06a9\u06cc",
        _ => "\u0633\u0627\u06cc\u0631 \u0647\u0632\u06cc\u0646\u0647 \u0645\u0633\u062a\u0642\u06cc\u0645"
    };

    public static string StatusLabel(ForeignExportCostStatus status) => status switch
    {
        ForeignExportCostStatus.Draft => "\u067e\u06cc\u0634\u200c\u0646\u0648\u06cc\u0633",
        ForeignExportCostStatus.Approved => "\u062a\u0623\u06cc\u06cc\u062f\u0634\u062f\u0647",
        _ => "\u0627\u0628\u0637\u0627\u0644\u200c\u0634\u062f\u0647"
    };
}
