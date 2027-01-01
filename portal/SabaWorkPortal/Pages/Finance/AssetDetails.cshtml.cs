using System.ComponentModel.DataAnnotations;
using System.Data;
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

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class AssetDetailsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty(SupportsGet = true)] public int AssetId { get; set; }
    [BindProperty] public PartInput Part { get; set; } = new();
    [BindProperty] public OperationInput Operation { get; set; } = new();

    public bool CanManage { get; private set; }
    public AssetHeader? Asset { get; private set; }
    public IReadOnlyList<PartRow> Parts { get; private set; } = [];
    public IReadOnlyList<SelectListItem> LocationOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> PersonnelOptions { get; private set; } = [];
    public IReadOnlyList<OperationRow> Operations { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class PartInput
    {
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        [Range(typeof(decimal), "0.0001", "999999999999999.9999", ParseLimitsInInvariantCulture = true)] public decimal AcquisitionCost { get; set; }
        [Range(typeof(decimal), "0", "999999999999999.9999", ParseLimitsInInvariantCulture = true)] public decimal AccumulatedDepreciation { get; set; }
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed class OperationInput
    {
        [Required] public string OperationType { get; set; } = "";
        [Required] public string OperationDateJalali { get; set; } = PersianDateFormatter.Today;
        public int? ToLocationId { get; set; }
        public int? ToPersonnelId { get; set; }
        [Range(0, 10)] public int? NewConditionCode { get; set; }
        [Range(typeof(decimal), "0", "999999999999999.9999", ParseLimitsInInvariantCulture = true)] public decimal? Amount { get; set; }
        [StringLength(80)] public string? DocumentNumber { get; set; }
        [Required, StringLength(1000)] public string Description { get; set; } = "";
    }

    public sealed record AssetHeader(int Id, string Code, string Name, string AssetTag, string? Category,
        string? LocationName, string? PersonnelName, decimal AcquisitionCost, decimal AccumulatedDepreciation,
        decimal ResidualValue, FinanceAssetStatus Status, DateOnly AcquisitionDate, decimal? CurrentAgeYears, decimal? EffectiveAgeYears, int? ConditionCode, int? SystemConditionCode, string? PreviousAssetCode, string? PictureReference);
    public sealed record PartRow(string Code, string Name, decimal AcquisitionCost,
        decimal AccumulatedDepreciation, decimal NetBookValue, bool IsActive, string? Description);
    public sealed record OperationRow(string OperationType, DateOnly OperationDate,
        string? FromLocation, string? ToLocation, string? FromPersonnel, string? ToPersonnel,
        decimal? Amount, string? DocumentNumber, string Description);

    private int CompanyId => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("شرکت فعال معتبر انتخاب نشده است.");
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    private async Task<bool> CanManageAsync(CancellationToken ct)
    {
        if (User.IsInRole("SuperAdmin")) return true;
        var role = await db.CompanyMemberships.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive)
            .Select(x => x.Role).FirstOrDefaultAsync(ct);
        return role is "CompanyAdmin" or "FinanceManager" or "CostAccountant";
    }

    private async Task LoadAsync(CancellationToken ct)
    {
        var companyId = CompanyId;
        CanManage = await CanManageAsync(ct);        LocationOptions = await db.FinanceAssetLocations.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.C1).ThenBy(x => x.C2).ThenBy(x => x.C3).ThenBy(x => x.C4)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        PersonnelOptions = await db.FinanceAssetPersonnels.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive).OrderBy(x => x.Code)
            .Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        Asset = await (
            from asset in db.FinanceFixedAssets.AsNoTracking()
            join location in db.FinanceAssetLocations.AsNoTracking()
                on new { asset.CompanyId, Id = asset.LocationId } equals new { location.CompanyId, Id = (int?)location.Id } into locationJoin
            from location in locationJoin.DefaultIfEmpty()
            join personnel in db.FinanceAssetPersonnels.AsNoTracking()
                on new { asset.CompanyId, Id = asset.PersonnelId } equals new { personnel.CompanyId, Id = (int?)personnel.Id } into personnelJoin
            from personnel in personnelJoin.DefaultIfEmpty()
            where asset.CompanyId == companyId && asset.Id == AssetId
            select new AssetHeader(asset.Id, asset.AssetCode, asset.Name, asset.AssetTag ?? "", asset.Category,
                location == null ? asset.LocationCode : location.Name,
                personnel == null ? null : personnel.Name,
                asset.AcquisitionCost, asset.AccumulatedDepreciation, asset.ResidualValue,
                asset.Status, asset.AcquisitionDate, asset.CurrentAgeYears, asset.EffectiveAgeYears, asset.ConditionCode, asset.SystemConditionCode, asset.PreviousAssetCode, asset.PictureReference)
        ).SingleOrDefaultAsync(ct);

        Parts = await db.FinanceFixedAssetParts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.AssetId == AssetId)
            .OrderBy(x => x.Code)
            .Select(x => new PartRow(x.Code, x.Name, x.AcquisitionCost, x.AccumulatedDepreciation,
                x.AcquisitionCost - x.AccumulatedDepreciation, x.IsActive, x.Description))
            .Take(500).ToListAsync(ct);

        Operations = await (
            from op in db.FinanceFixedAssetOperations.AsNoTracking()
            join fromLocation in db.FinanceAssetLocations.AsNoTracking()
                on new { op.CompanyId, Id = op.FromLocationId } equals new { fromLocation.CompanyId, Id = (int?)fromLocation.Id } into fromLocationJoin
            from fromLocation in fromLocationJoin.DefaultIfEmpty()
            join toLocation in db.FinanceAssetLocations.AsNoTracking()
                on new { op.CompanyId, Id = op.ToLocationId } equals new { toLocation.CompanyId, Id = (int?)toLocation.Id } into toLocationJoin
            from toLocation in toLocationJoin.DefaultIfEmpty()
            join fromPerson in db.FinanceAssetPersonnels.AsNoTracking()
                on new { op.CompanyId, Id = op.FromPersonnelId } equals new { fromPerson.CompanyId, Id = (int?)fromPerson.Id } into fromPersonJoin
            from fromPerson in fromPersonJoin.DefaultIfEmpty()
            join toPerson in db.FinanceAssetPersonnels.AsNoTracking()
                on new { op.CompanyId, Id = op.ToPersonnelId } equals new { toPerson.CompanyId, Id = (int?)toPerson.Id } into toPersonJoin
            from toPerson in toPersonJoin.DefaultIfEmpty()
            where op.CompanyId == companyId && op.AssetId == AssetId
            orderby op.OperationDate descending, op.Id descending
            select new OperationRow(op.OperationType, op.OperationDate,
                fromLocation == null ? null : fromLocation.Name,
                toLocation == null ? null : toLocation.Name,
                fromPerson == null ? null : fromPerson.Name,
                toPerson == null ? null : toPerson.Name,
                op.Amount, op.DocumentNumber, op.Description)
        ).Take(500).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        await LoadAsync(ct);
        if (Asset is null) return NotFound();
        Notice = TempData["AssetDetailsNotice"] as string;
        Error = TempData["AssetDetailsError"] as string;
        return Page();
    }

    public async Task<IActionResult> OnPostCreatePartAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        var asset = await db.FinanceFixedAssets.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == AssetId && x.Status == FinanceAssetStatus.Active, ct);
        if (asset is null) return NotFound();

        Part.Code = (Part.Code ?? "").Trim().ToUpperInvariant();
        Part.Name = (Part.Name ?? "").Trim();
        if (Part.AccumulatedDepreciation > Part.AcquisitionCost)
            ModelState.AddModelError("Part.AccumulatedDepreciation", "استهلاک انباشته جزء نمی‌تواند از بهای تحصیل آن بیشتر باشد.");
        if (await db.FinanceFixedAssetParts.AnyAsync(x =>
            x.CompanyId == companyId && x.AssetId == AssetId && x.Code == Part.Code, ct))
            ModelState.AddModelError("Part.Code", "کد جزء برای این دارایی تکراری است.");

        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        db.FinanceFixedAssetParts.Add(new FinanceFixedAssetPart
        {
            CompanyId = companyId, AssetId = asset.Id, Code = Part.Code, Name = Part.Name,
            AcquisitionCost = Part.AcquisitionCost, AccumulatedDepreciation = Part.AccumulatedDepreciation,
            Description = string.IsNullOrWhiteSpace(Part.Description) ? null : Part.Description.Trim()
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceFixedAssetPart), EntityId = $"{asset.AssetCode}/{Part.Code}",
            ActionKey = "AssetPartRegistered",
            NewValue = $"Asset={asset.AssetCode};Cost={Part.AcquisitionCost};AccumulatedDepreciation={Part.AccumulatedDepreciation}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["AssetDetailsNotice"] = "جزء دارایی ثبت شد؛ اثر مالی آن تا زمان تأیید و ثبت سند جداگانه اعمال نمی‌شود.";
        return RedirectToPage(new { assetId = AssetId });
    }

    public async Task<IActionResult> OnPostRegisterOperationAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        var asset = await db.FinanceFixedAssets.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == AssetId && x.Status == FinanceAssetStatus.Active, ct);
        if (asset is null) return NotFound();

        var type = (Operation.OperationType ?? "").Trim();
        if (type is not ("LocationTransfer" or "CustodyTransfer" or "RepairRecord" or "ConditionChange"))
            ModelState.AddModelError("Operation.OperationType", "نوع عملیات انتخاب‌شده مجاز نیست.");
        if (!TryParseJalali(Operation.OperationDateJalali, out var operationDate))
            ModelState.AddModelError("Operation.OperationDateJalali", "تاریخ عملیات را به‌صورت شمسی معتبر وارد کنید.");
        else if (operationDate < asset.AcquisitionDate)
            ModelState.AddModelError("Operation.OperationDateJalali", "تاریخ عملیات نمی‌تواند پیش از تاریخ تحصیل دارایی باشد.");

        int? toLocationId = null;
        int? toPersonnelId = null;
        if (type == "LocationTransfer")
        {
            if (Operation.ToLocationId is not int locationId)
                ModelState.AddModelError("Operation.ToLocationId", "مکان مقصد را انتخاب کنید.");
            else if (!await db.FinanceAssetLocations.AnyAsync(x =>
                x.CompanyId == companyId && x.Id == locationId && x.IsActive, ct))
                ModelState.AddModelError("Operation.ToLocationId", "مکان مقصد معتبر نیست.");
            else if (asset.LocationId == locationId)
                ModelState.AddModelError("Operation.ToLocationId", "مکان مقصد با مکان فعلی یکسان است.");
            else toLocationId = locationId;
        }
        if (type == "CustodyTransfer")
        {
            if (Operation.ToPersonnelId is not int personnelId)
                ModelState.AddModelError("Operation.ToPersonnelId", "مسئول جدید را انتخاب کنید.");
            else if (!await db.FinanceAssetPersonnels.AnyAsync(x =>
                x.CompanyId == companyId && x.Id == personnelId && x.IsActive, ct))
                ModelState.AddModelError("Operation.ToPersonnelId", "مسئول انتخاب‌شده معتبر نیست.");
            else if (asset.PersonnelId == personnelId)
                ModelState.AddModelError("Operation.ToPersonnelId", "مسئول جدید با مسئول فعلی یکسان است.");
            else toPersonnelId = personnelId;
        }

        if (type == "ConditionChange")
        {
            if (Operation.NewConditionCode is not int newCondition || newCondition is < 0 or > 10)
                ModelState.AddModelError("Operation.NewConditionCode", "وضعیت جدید دارایی را بین صفر تا ده انتخاب کنید.");
            else if (asset.ConditionCode == newCondition)
                ModelState.AddModelError("Operation.NewConditionCode", "وضعیت جدید با وضعیت فعلی یکسان است.");
        }
        if (Operation.Amount is < 0)
            ModelState.AddModelError("Operation.Amount", "مبلغ عملیات نمی‌تواند منفی باشد.");
        Operation.Description = (Operation.Description ?? "").Trim();
        Operation.DocumentNumber = string.IsNullOrWhiteSpace(Operation.DocumentNumber) ? null : Operation.DocumentNumber.Trim();
        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var operation = new FinanceFixedAssetOperation
        {
            CompanyId = companyId, AssetId = asset.Id, OperationType = type, OperationDate = operationDate,
            FromLocationId = asset.LocationId, ToLocationId = toLocationId,
            FromPersonnelId = asset.PersonnelId, ToPersonnelId = toPersonnelId,
            PreviousConditionCode = asset.ConditionCode, NewConditionCode = type == "ConditionChange" ? Operation.NewConditionCode : null,
            Amount = Operation.Amount,
            DocumentNumber = Operation.DocumentNumber, Description = Operation.Description,
            CreatedByUserId = UserId, CreatedAtUtc = DateTime.UtcNow
        };
        db.FinanceFixedAssetOperations.Add(operation);

        if (type == "LocationTransfer")
        {
            var location = await db.FinanceAssetLocations.SingleAsync(x =>
                x.CompanyId == companyId && x.Id == toLocationId, ct);
            asset.LocationId = location.Id;
            asset.LocationCode = location.Code;
        }
        else if (type == "CustodyTransfer")
        {
            asset.PersonnelId = toPersonnelId;
        }
        else if (type == "ConditionChange")
        {
            asset.ConditionCode = Operation.NewConditionCode;
        }

        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceFixedAsset), EntityId = asset.AssetCode,
            ActionKey = type, NewValue = $"OperationDate={operationDate:yyyy-MM-dd};ToLocation={toLocationId};ToPersonnel={toPersonnelId};NewCondition={Operation.NewConditionCode};Amount={Operation.Amount};Document={Operation.DocumentNumber}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["AssetDetailsNotice"] = type switch
        {
            "LocationTransfer" => "انتقال مکانی دارایی در دفتر عملیات ثبت شد.",
            "CustodyTransfer" => "تحویل و تحول مسئول دارایی ثبت شد.",
            "ConditionChange" => "تغییر وضعیت فیزیکی دارایی ثبت شد.",
            _ => "سابقه تعمیر دارایی ثبت شد."
        };
        return RedirectToPage(new { assetId = AssetId });
    }

    private static bool TryParseJalali(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim().Replace('-', '/');
        var persianDigits = "۰۱۲۳۴۵۶۷۸۹";
        var arabicDigits = "٠١٢٣٤٥٦٧٨٩";
        for (var i = 0; i < 10; i++)
        {
            normalized = normalized.Replace(persianDigits[i], (char)('0' + i));
            normalized = normalized.Replace(arabicDigits[i], (char)('0' + i));
        }
        var parts = normalized.Split('/', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 3 || !int.TryParse(parts[0], out var year)
            || !int.TryParse(parts[1], out var month) || !int.TryParse(parts[2], out var day)) return false;
        try
        {
            date = DateOnly.FromDateTime(new PersianCalendar().ToDateTime(year, month, day, 0, 0, 0, 0));
            return true;
        }
        catch (ArgumentOutOfRangeException) { return false; }
    }
}
