using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.Production;

[Authorize]
public sealed class IndexModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<InventoryItem> Items { get; private set; } = [];
    public IReadOnlyList<ProductionBom> Boms { get; private set; } = [];
    public IReadOnlyList<ProductionOrder> Orders { get; private set; } = [];
    public IReadOnlyList<ProductionMaterialRequirement> Requirements { get; private set; } = [];
    public string? Notice { get; private set; }
    public bool CanManage { get; private set; }

    [BindProperty] public string BomCode { get; set; } = "";
    [BindProperty] public string BomName { get; set; } = "";
    [BindProperty] public int ProductItemId { get; set; }
    [BindProperty] public int MaterialItemId { get; set; }
    [BindProperty] public decimal QuantityPerUnit { get; set; }
    [BindProperty] public decimal ScrapAllowancePercent { get; set; }
    [BindProperty] public string MaterialUnit { get; set; } = "";
    [BindProperty] public string? OperationName { get; set; }

    [BindProperty] public int OrderBomId { get; set; }
    [BindProperty] public string OrderNumber { get; set; } = "";
    [BindProperty] public decimal PlannedQuantity { get; set; }
    [BindProperty] public DateTime? PlannedStartUtc { get; set; }
    [BindProperty] public DateTime? PlannedEndUtc { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<string?> ActiveRoleAsync()
    {
        if (string.IsNullOrWhiteSpace(UserId) || db.CurrentCompanyId is not > 0) return null;
        return await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == db.CurrentCompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync();
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager";
        await LoadAsync();
        Notice = TempData["Notice"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostCreateBomAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager")) return Forbid();

        BomCode = BomCode.Trim();
        BomName = BomName.Trim();
        MaterialUnit = MaterialUnit.Trim();
        if (BomCode.Length is < 2 or > 64 || BomName.Length is < 2 or > 200 ||
            ProductItemId <= 0 || MaterialItemId <= 0 || QuantityPerUnit <= 0 ||
            ScrapAllowancePercent is < 0 or > 100 || MaterialUnit.Length is < 1 or > 30)
            ModelState.AddModelError(string.Empty, "اطلاعات فرمول ساخت معتبر نیست؛ مقادیر و واحدها را بررسی کنید.");

        var product = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == ProductItemId);
        var material = await db.InventoryItems.SingleOrDefaultAsync(x => x.Id == MaterialItemId);
        if (product is null || material is null)
            ModelState.AddModelError(string.Empty, "کالای محصول و ماده اولیه باید از فهرست اقلام همین شرکت انتخاب شوند.");

        if (!ModelState.IsValid)
        {
            CanManage = true;
            await LoadAsync();
            return Page();
        }

        var duplicate = await db.ProductionBoms.AnyAsync(x =>
            x.Code == BomCode && x.ProductItemId == ProductItemId && x.Revision == 1);
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "این کد و نسخه فرمول برای محصول انتخاب‌شده قبلاً ثبت شده است.");
            CanManage = true;
            await LoadAsync();
            return Page();
        }

        var bom = new ProductionBom
        {
            Code = BomCode, Name = BomName, ProductItemId = ProductItemId,
            Revision = 1, Status = ProductionBomStatus.Draft,
            CreatedByUserId = UserId, CreatedAtUtc = DateTime.UtcNow
        };
        bom.Lines.Add(new ProductionBomLine
        {
            CompanyId = db.CurrentCompanyId!.Value,
            MaterialItemId = MaterialItemId, Sequence = 1,
            QuantityPerUnit = QuantityPerUnit,
            ScrapAllowancePercent = ScrapAllowancePercent,
            Unit = MaterialUnit, OperationName = string.IsNullOrWhiteSpace(OperationName) ? null : OperationName.Trim()
        });
        db.ProductionBoms.Add(bom);
        await db.SaveChangesAsync();
        TempData["Notice"] = "نسخه اولیه فرمول ساخت ثبت شد؛ تا زمان تأیید قابل استفاده در دستور تولید نیست.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostApproveBomAsync(int id)
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        if (!(User.IsInRole("SuperAdmin") || role == "CompanyAdmin")) return Forbid();

        var bom = await db.ProductionBoms.Include(x => x.Lines).SingleOrDefaultAsync(x => x.Id == id);
        if (bom is null) return NotFound();
        if (bom.Status != ProductionBomStatus.Draft || bom.Lines.Count == 0)
        {
            TempData["Notice"] = "فقط فرمول پیش‌نویس دارای ردیف مواد قابل تأیید است.";
            return RedirectToPage();
        }
        bom.Status = ProductionBomStatus.Approved;
        bom.ApprovedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync();
        TempData["Notice"] = "فرمول ساخت تأیید شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateOrderAsync()
    {
        var role = await ActiveRoleAsync();
        if (role is null) return Forbid();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "ProductionManager")) return Forbid();

        OrderNumber = OrderNumber.Trim();
        if (OrderNumber.Length is < 3 or > 64 || PlannedQuantity <= 0 ||
            (PlannedStartUtc.HasValue && PlannedEndUtc.HasValue && PlannedEndUtc < PlannedStartUtc))
            ModelState.AddModelError(string.Empty, "شماره دستور، مقدار برنامه‌ریزی و بازه زمانی را بررسی کنید.");

        var bom = await db.ProductionBoms.Include(x => x.Lines)
            .SingleOrDefaultAsync(x => x.Id == OrderBomId && x.Status == ProductionBomStatus.Approved);
        if (bom is null)
            ModelState.AddModelError(string.Empty, "فقط فرمول ساخت تأییدشده برای ایجاد دستور تولید قابل استفاده است.");

        if (!ModelState.IsValid)
        {
            CanManage = true;
            await LoadAsync();
            return Page();
        }

        if (await db.ProductionOrders.AnyAsync(x => x.OrderNumber == OrderNumber))
        {
            ModelState.AddModelError(string.Empty, "شماره دستور تولید تکراری است.");
            CanManage = true;
            await LoadAsync();
            return Page();
        }

        Requirements = ProductionPlanningCalculator.CalculateRequirements(bom!.Lines, PlannedQuantity);
        db.ProductionOrders.Add(new ProductionOrder
        {
            OrderNumber = OrderNumber, BomId = bom.Id, PlannedQuantity = PlannedQuantity,
            Status = ProductionOrderStatus.Planned, PlannedStartUtc = PlannedStartUtc,
            PlannedEndUtc = PlannedEndUtc, CreatedByUserId = UserId, CreatedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync();
        TempData["Notice"] = "دستور تولید برنامه‌ریزی شد. این مرحله هنوز موجودی را رزرو یا مصرف نمی‌کند.";
        return RedirectToPage();
    }

    private async Task LoadAsync()
    {
        Items = await db.InventoryItems.AsNoTracking().Where(x => x.IsActive)
            .OrderBy(x => x.Sku).ToListAsync();
        Boms = await db.ProductionBoms.AsNoTracking().Include(x => x.Lines)
            .OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync();
        Orders = await db.ProductionOrders.AsNoTracking()
            .OrderByDescending(x => x.CreatedAtUtc).Take(100).ToListAsync();
    }
}
