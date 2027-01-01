using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ForeignTrade;

[Authorize]
public sealed class ContainersModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    public sealed class ContainerInput
    {
        [Range(1, int.MaxValue)] public int ShipmentId { get; set; }
        [Required, StringLength(30)] public string ContainerNumber { get; set; } = "";
        [StringLength(50)] public string SealNumber { get; set; } = "";
        [StringLength(20)] public string ContainerType { get; set; } = "";
        [StringLength(20)] public string SizeCode { get; set; } = "";
        [Range(typeof(decimal), "0", "999999999", ParseLimitsInInvariantCulture = true)] public decimal TareWeightKg { get; set; }
        [Range(typeof(decimal), "0", "999999999", ParseLimitsInInvariantCulture = true)] public decimal VerifiedGrossMassKg { get; set; }
        [Range(1, int.MaxValue)] public int PackageCount { get; set; } = 1;
        [Range(typeof(decimal), "0", "999999999", ParseLimitsInInvariantCulture = true)] public decimal NetWeightKg { get; set; }
        [Range(typeof(decimal), "0", "999999999", ParseLimitsInInvariantCulture = true)] public decimal GrossWeightKg { get; set; }
        [StringLength(1000)] public string Notes { get; set; } = "";
    }

    [BindProperty] public ContainerInput Input { get; set; } = new();
    public IReadOnlyList<ForeignExportShipment> Shipments { get; private set; } = [];
    public IReadOnlyList<ForeignExportShipmentContainer> Containers { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        await LoadAsync(companyId, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");

        Input.ContainerNumber = (Input.ContainerNumber ?? "").Trim().ToUpperInvariant();
        Input.SealNumber = (Input.SealNumber ?? "").Trim();
        Input.ContainerType = (Input.ContainerType ?? "").Trim();
        Input.SizeCode = (Input.SizeCode ?? "").Trim().ToUpperInvariant();
        Input.Notes = (Input.Notes ?? "").Trim();

        var shipment = await db.ForeignExportShipments.FirstOrDefaultAsync(
            x => x.CompanyId == companyId && x.Id == Input.ShipmentId, ct);
        if (shipment is null)
            ModelState.AddModelError("Input.ShipmentId", "محموله انتخاب‌شده وجود ندارد یا متعلق به شرکت جاری نیست.");

        if (Input.GrossWeightKg < Input.NetWeightKg)
            ModelState.AddModelError("Input.GrossWeightKg", "وزن ناخالص کالا نمی‌تواند کمتر از وزن خالص باشد.");
        if (Input.VerifiedGrossMassKg > 0 && Input.VerifiedGrossMassKg < Input.TareWeightKg + Input.GrossWeightKg)
            ModelState.AddModelError("Input.VerifiedGrossMassKg", "وزن ناخالص تأییدشده باید حداقل برابر وزن خالی کانتینر به‌علاوه وزن ناخالص کالا باشد.");

        var duplicate = await db.ForeignExportShipmentContainers.AnyAsync(
            x => x.CompanyId == companyId && x.ContainerNumber == Input.ContainerNumber, ct);
        if (duplicate)
            ModelState.AddModelError("Input.ContainerNumber", "این شماره کانتینر قبلاً در شرکت ثبت شده است.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, ct);
            return Page();
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (string.IsNullOrWhiteSpace(userId)) return Challenge();

        var now = DateTime.UtcNow;
        db.ForeignExportShipmentContainers.Add(new ForeignExportShipmentContainer
        {
            CompanyId = companyId,
            ShipmentId = shipment!.Id,
            ContainerNumber = Input.ContainerNumber,
            SealNumber = Input.SealNumber,
            ContainerType = Input.ContainerType,
            SizeCode = Input.SizeCode,
            TareWeightKg = Input.TareWeightKg,
            VerifiedGrossMassKg = Input.VerifiedGrossMassKg,
            PackageCount = Input.PackageCount,
            NetWeightKg = Input.NetWeightKg,
            GrossWeightKg = Input.GrossWeightKg,
            Notes = Input.Notes,
            Status = ForeignExportContainerStatus.Planned,
            CreatedByUserId = userId,
            CreatedAtUtc = now,
            UpdatedAtUtc = now
        });
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostChangeStatusAsync(int id, ForeignExportContainerStatus status, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (companyScope.CompanyId is not int companyId || companyId <= 0) return RedirectToPage("/Companies/Select");
        var item = await db.ForeignExportShipmentContainers
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == id, ct);
        if (item is null) return NotFound();
        if (!Enum.IsDefined(status)) return BadRequest();

        var validTransition = status == item.Status ||
            (status != ForeignExportContainerStatus.Cancelled && (int)status == (int)item.Status + 1) ||
            status == ForeignExportContainerStatus.Cancelled;
        if (!validTransition) return BadRequest("تغییر وضعیت کانتینر با ترتیب مجاز عملیات سازگار نیست.");
        if (status == ForeignExportContainerStatus.Sealed && string.IsNullOrWhiteSpace(item.SealNumber))
            return BadRequest("پیش از ثبت وضعیت پلمب‌شده، شماره پلمب را وارد کنید.");
        if (status == ForeignExportContainerStatus.Loaded && item.VerifiedGrossMassKg <= 0)
            return BadRequest("پیش از بارگیری، وزن ناخالص تأییدشده (VGM) باید ثبت شود.");

        var now = DateTime.UtcNow;
        item.Status = status;
        if (status == ForeignExportContainerStatus.Stuffed) item.StuffedAtUtc ??= now;
        if (status == ForeignExportContainerStatus.Sealed) item.SealedAtUtc ??= now;
        if (status == ForeignExportContainerStatus.GateIn) item.GateInAtUtc ??= now;
        if (status == ForeignExportContainerStatus.Loaded) item.LoadedAtUtc ??= now;
        item.UpdatedAtUtc = now;
        await db.SaveChangesAsync(ct);
        return RedirectToPage();
    }

    private async Task LoadAsync(int companyId, CancellationToken ct)
    {
        Containers = await db.ForeignExportShipmentContainers.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);

        var shipmentIds = Containers.Select(x => x.ShipmentId).Distinct().ToArray();
        Shipments = await db.ForeignExportShipments.AsNoTracking()
            .Where(x => x.CompanyId == companyId && (x.Status != ForeignExportShipmentStatus.Cancelled || shipmentIds.Contains(x.Id)))
            .OrderByDescending(x => x.CreatedAtUtc).ToListAsync(ct);
    }
}
