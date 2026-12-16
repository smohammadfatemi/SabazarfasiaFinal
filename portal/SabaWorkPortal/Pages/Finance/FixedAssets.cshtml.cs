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
public sealed class FixedAssetsModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public AssetInput Input { get; set; } = new();
    [BindProperty] public string DepreciationDateJalali { get; set; } = PersianDateFormatter.Today;
    [BindProperty] public int DepreciationFiscalPeriodId { get; set; }

    public bool CanManage { get; private set; }
    public IReadOnlyList<SelectListItem> AssetAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AccumulatedAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> ExpenseAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CostCenterOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> PeriodOptions { get; private set; } = [];
    public IReadOnlyList<AssetRow> Assets { get; private set; } = [];
    public string? Notice { get; private set; }
    public string? Error { get; private set; }

    public sealed class AssetInput
    {
        [Required, StringLength(40)] public string AssetCode { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        [Required, StringLength(40)] public string AssetTag { get; set; } = "";
        [StringLength(100)] public string? SerialNumber { get; set; }
        [Required, StringLength(100)] public string LocationCode { get; set; } = "";
        [Required, StringLength(80)] public string AcquisitionDocumentNumber { get; set; } = "";
        [StringLength(160)] public string? SupplierName { get; set; }
        [Range(1, int.MaxValue)] public int CostCenterId { get; set; }
        [StringLength(100)] public string? Category { get; set; }
        [Required] public string AcquisitionDateJalali { get; set; } = PersianDateFormatter.Today;
        [Required] public decimal AcquisitionCost { get; set; }
        [Range(typeof(decimal), "0", "999999999999999.9999")] public decimal ResidualValue { get; set; }
        [Range(1, 1200)] public int UsefulLifeMonths { get; set; } = 60;
        public FinanceDepreciationMethod DepreciationMethod { get; set; } = FinanceDepreciationMethod.StraightLine;
        [Range(1, int.MaxValue)] public int AssetAccountId { get; set; }
        [Range(1, int.MaxValue)] public int AccumulatedDepreciationAccountId { get; set; }
        [Range(1, int.MaxValue)] public int DepreciationExpenseAccountId { get; set; }
    }

    public sealed record AssetRow(int Id, string Code, string Name, string? Category,
        DateOnly AcquisitionDate, decimal Cost, decimal Residual, int UsefulLifeMonths,
        decimal AccumulatedDepreciation, decimal NetBookValue, decimal MonthlyEstimate,
        FinanceDepreciationMethod Method, FinanceAssetStatus Status,
        string AssetTag, string? SerialNumber, string LocationCode, string AcquisitionDocumentNumber,
        string? SupplierName, string? CostCenterCode,
        string AssetAccountCode, string AccumulatedAccountCode, string ExpenseAccountCode);

    private int CompanyId => companyScope.CompanyId is > 0 and int id
        ? id : throw new InvalidOperationException("ابتدا شرکت فعال را انتخاب کنید.");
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
        CanManage = await CanManageAsync(ct);
        AssetAccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting
                && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Debit)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        AccumulatedAccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting
                && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Credit)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        ExpenseAccountOptions = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting
                && x.AccountType == FinanceAccountType.Expense)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        CostCenterOptions = await db.FinanceCostCenters.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        PeriodOptions = await db.FinanceFiscalPeriods.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.Status == FinancePeriodStatus.Open)
            .OrderByDescending(x => x.StartDate)
            .Select(x => new SelectListItem(x.Name + " (" + x.Code + ")", x.Id.ToString())).ToListAsync(ct);

        var rows = await (
            from asset in db.FinanceFixedAssets.AsNoTracking()
            join assetAccount in db.FinanceAccounts.AsNoTracking()
                on new { asset.CompanyId, AccountId = asset.AssetAccountId }
                equals new { assetAccount.CompanyId, AccountId = assetAccount.Id }
            join accumulatedAccount in db.FinanceAccounts.AsNoTracking()
                on new { asset.CompanyId, AccountId = asset.AccumulatedDepreciationAccountId }
                equals new { accumulatedAccount.CompanyId, AccountId = accumulatedAccount.Id }
            join expenseAccount in db.FinanceAccounts.AsNoTracking()
                on new { asset.CompanyId, AccountId = asset.DepreciationExpenseAccountId }
                equals new { expenseAccount.CompanyId, AccountId = expenseAccount.Id }
            join costCenter in db.FinanceCostCenters.AsNoTracking()
                on new { asset.CompanyId, CostCenterId = asset.CostCenterId }
                equals new { costCenter.CompanyId, CostCenterId = (int?)costCenter.Id } into costCenterJoin
            from costCenter in costCenterJoin.DefaultIfEmpty()
            where asset.CompanyId == companyId
            orderby asset.AssetCode
            select new
            {
                asset.Id, asset.AssetCode, asset.Name, asset.Category, asset.AcquisitionDate,
                asset.AcquisitionCost, asset.ResidualValue, asset.UsefulLifeMonths,
                asset.AccumulatedDepreciation, asset.DepreciationMethod, asset.Status,
                asset.AssetTag, asset.SerialNumber, asset.LocationCode, asset.AcquisitionDocumentNumber, asset.SupplierName,
                CostCenterCode = costCenter == null ? null : costCenter.Code,
                AssetAccountCode = assetAccount.Code, AccumulatedAccountCode = accumulatedAccount.Code,
                ExpenseAccountCode = expenseAccount.Code
            }).Take(500).ToListAsync(ct);

        Assets = rows.Select(x =>
        {
            var remaining = Math.Max(0m, x.AcquisitionCost - x.ResidualValue - x.AccumulatedDepreciation);
            var monthly = FixedAssetDepreciationCalculator.CalculateMonthly(x.AcquisitionCost, x.ResidualValue,
                x.AccumulatedDepreciation, x.UsefulLifeMonths, x.DepreciationMethod);
            return new AssetRow(x.Id, x.AssetCode, x.Name, x.Category, x.AcquisitionDate,
                x.AcquisitionCost, x.ResidualValue, x.UsefulLifeMonths, x.AccumulatedDepreciation,
                Math.Max(x.ResidualValue, x.AcquisitionCost - x.AccumulatedDepreciation),
                Math.Min(monthly, remaining), x.DepreciationMethod, x.Status,
                x.AssetTag ?? "", x.SerialNumber, x.LocationCode ?? "", x.AcquisitionDocumentNumber ?? "",
                x.SupplierName, x.CostCenterCode, x.AssetAccountCode, x.AccumulatedAccountCode, x.ExpenseAccountCode);
        }).ToArray();
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["FinanceAssetNotice"] as string;
        Error = TempData["FinanceAssetError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        Input.AssetCode = (Input.AssetCode ?? "").Trim().ToUpperInvariant();
        Input.Name = (Input.Name ?? "").Trim();
        Input.AssetTag = (Input.AssetTag ?? "").Trim().ToUpperInvariant();
        Input.SerialNumber = string.IsNullOrWhiteSpace(Input.SerialNumber) ? null : Input.SerialNumber.Trim();
        Input.LocationCode = (Input.LocationCode ?? "").Trim();
        Input.AcquisitionDocumentNumber = (Input.AcquisitionDocumentNumber ?? "").Trim();
        Input.SupplierName = string.IsNullOrWhiteSpace(Input.SupplierName) ? null : Input.SupplierName.Trim();
        Input.Category = string.IsNullOrWhiteSpace(Input.Category) ? null : Input.Category.Trim();

        if (Input.AcquisitionCost <= 0m || Input.AcquisitionCost > 999999999999999.9999m)
            ModelState.AddModelError("Input.AcquisitionCost", "بهای تحصیل باید بیشتر از صفر و در محدوده مجاز باشد.");
        if (Input.ResidualValue < 0m || Input.ResidualValue > 999999999999999.9999m)
            ModelState.AddModelError("Input.ResidualValue", "ارزش اسقاط نمی‌تواند منفی یا خارج از محدوده مجاز باشد.");
        var hasDate = TryParseJalali(Input.AcquisitionDateJalali, out var acquisitionDate);
        if (!hasDate) ModelState.AddModelError("Input.AcquisitionDateJalali", "تاریخ خرید را شمسی و با قالب ۱۴۰۵/۰۹/۲۴ وارد کنید.");
        if (Input.ResidualValue >= Input.AcquisitionCost)
            ModelState.AddModelError("Input.ResidualValue", "ارزش اسقاط باید کمتر از بهای تحصیل باشد.");
        if (Input.DepreciationMethod is not (FinanceDepreciationMethod.StraightLine or FinanceDepreciationMethod.DecliningBalance))
            ModelState.AddModelError("Input.DepreciationMethod", "در این مرحله روش خط مستقیم یا مانده نزولی قابل استفاده است؛ روش تولیدی پس از ثبت داده مقدار تولید فعال می‌شود.");
        if (await db.FinanceFixedAssets.AnyAsync(x => x.CompanyId == companyId && x.AssetCode == Input.AssetCode, ct))
            ModelState.AddModelError("Input.AssetCode", "کد دارایی در شرکت فعال تکراری است.");
        if (await db.FinanceFixedAssets.AnyAsync(x => x.CompanyId == companyId && x.AssetTag == Input.AssetTag, ct))
            ModelState.AddModelError("Input.AssetTag", "برچسب دارایی در شرکت فعال تکراری است.");
        var costCenter = await db.FinanceCostCenters.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Input.CostCenterId && x.IsActive, ct);
        if (costCenter is null)
            ModelState.AddModelError("Input.CostCenterId", "مرکز هزینه باید فعال و متعلق به شرکت انتخاب‌شده باشد.");

        var ids = new[] { Input.AssetAccountId, Input.AccumulatedDepreciationAccountId, Input.DepreciationExpenseAccountId };
        if (ids.Distinct().Count() != 3)
            ModelState.AddModelError("Input.AssetAccountId", "سه سرفصل دارایی، استهلاک انباشته و هزینه استهلاک باید مستقل باشند.");

        var assetAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Input.AssetAccountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Debit, ct);
        var accumulatedAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Input.AccumulatedDepreciationAccountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Credit, ct);
        var expenseAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == Input.DepreciationExpenseAccountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Expense, ct);
        if (assetAccount is null || accumulatedAccount is null || expenseAccount is null)
            ModelState.AddModelError("Input.AssetAccountId", "سرفصل‌های انتخابی با ماهیت دارایی، استهلاک انباشته و هزینه استهلاک مطابقت ندارند.");

        if (!ModelState.IsValid)
        {
            Error = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage));
            await LoadAsync(ct);
            return Page();
        }

        db.FinanceFixedAssets.Add(new FinanceFixedAsset
        {
            CompanyId = companyId, AssetCode = Input.AssetCode, Name = Input.Name,
            Category = Input.Category, AcquisitionDate = acquisitionDate,
            AssetTag = Input.AssetTag, SerialNumber = Input.SerialNumber, LocationCode = Input.LocationCode,
            AcquisitionDocumentNumber = Input.AcquisitionDocumentNumber, SupplierName = Input.SupplierName,
            CostCenterId = costCenter!.Id,
            AcquisitionCost = Input.AcquisitionCost, ResidualValue = Input.ResidualValue,
            UsefulLifeMonths = Input.UsefulLifeMonths, DepreciationMethod = Input.DepreciationMethod,
            AccumulatedDepreciation = 0m, AssetAccountId = assetAccount!.Id,
            AccumulatedDepreciationAccountId = accumulatedAccount!.Id,
            DepreciationExpenseAccountId = expenseAccount!.Id,
            Status = FinanceAssetStatus.Active, CreatedByUserId = UserId, CreatedAtUtc = DateTime.UtcNow
        });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceFixedAsset), EntityId = Input.AssetCode,
            ActionKey = "Created", NewValue = $"Cost={Input.AcquisitionCost};Residual={Input.ResidualValue};LifeMonths={Input.UsefulLifeMonths};Method={Input.DepreciationMethod};Source={Input.AcquisitionDocumentNumber};CostCenter={costCenter!.Code};Location={Input.LocationCode};Tag={Input.AssetTag}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        TempData["FinanceAssetNotice"] = "دارایی ثابت ثبت و به سرفصل‌های دفتر کل متصل شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateDepreciationJournalAsync(int assetId, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        var companyId = CompanyId;
        if (!TryParseJalali(DepreciationDateJalali, out var depreciationDate))
            return await InvalidAsync("تاریخ استهلاک را شمسی و با قالب ۱۴۰۵/۰۹/۲۴ وارد کنید.", ct);
        var asset = await db.FinanceFixedAssets.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == assetId && x.Status == FinanceAssetStatus.Active, ct);
        if (asset is null) return NotFound();
        if (depreciationDate < asset.AcquisitionDate)
            return await InvalidAsync("تاریخ استهلاک نمی‌تواند قبل از تاریخ تحصیل دارایی باشد.", ct);
        if (asset.DepreciationMethod == FinanceDepreciationMethod.UnitsOfProduction)
            return await InvalidAsync("برای روش تولیدی، ابتدا باید مقدار تولید قابل انتساب به دارایی ثبت شود.", ct);

        var period = await db.FinanceFiscalPeriods.SingleOrDefaultAsync(x =>
            x.CompanyId == companyId && x.Id == DepreciationFiscalPeriodId
            && x.Status == FinancePeriodStatus.Open
            && x.StartDate <= depreciationDate && x.EndDate >= depreciationDate, ct);
        if (period is null)
            return await InvalidAsync("تاریخ استهلاک باید داخل یک دوره مالی باز انتخاب‌شده باشد.", ct);

        var amount = decimal.Round(Math.Min(FixedAssetDepreciationCalculator.CalculateMonthly(asset.AcquisitionCost, asset.ResidualValue,
            asset.AccumulatedDepreciation, asset.UsefulLifeMonths, asset.DepreciationMethod),
            Math.Max(0m, asset.AcquisitionCost - asset.ResidualValue - asset.AccumulatedDepreciation)),
            4, MidpointRounding.AwayFromZero);
        if (amount <= 0m) return await InvalidAsync("دارایی به ارزش اسقاط رسیده یا مبلغ استهلاک آن صفر است.", ct);

        var calendar = new PersianCalendar();
        var dateTime = depreciationDate.ToDateTime(TimeOnly.MinValue);
        var jalaliYear = calendar.GetYear(dateTime);
        var jalaliMonth = calendar.GetMonth(dateTime);
        var monthStart = DateOnly.FromDateTime(calendar.ToDateTime(jalaliYear, jalaliMonth, 1, 0, 0, 0, 0));
        var monthEnd = DateOnly.FromDateTime(calendar.ToDateTime(jalaliYear, jalaliMonth,
            calendar.GetDaysInMonth(jalaliYear, jalaliMonth), 0, 0, 0, 0));
        var sourceId = asset.Id.ToString(CultureInfo.InvariantCulture);
        var exists = await db.FinanceJournals.AnyAsync(x =>
            x.CompanyId == companyId && x.SourceModule == "Finance"
            && x.SourceDocumentType == "FixedAssetDepreciation" && x.SourceDocumentId == sourceId
            && x.JournalDate >= monthStart && x.JournalDate <= monthEnd, ct);
        if (exists) return await InvalidAsync("برای این دارایی در این ماه قبلاً سند استهلاک ایجاد شده است.", ct);

        var number = $"FA-DEP-{asset.Id}-{jalaliYear:0000}{jalaliMonth:00}";
        if (await db.FinanceJournals.AnyAsync(x => x.CompanyId == companyId && x.Number == number, ct))
            return await InvalidAsync("شماره سند استهلاک تکراری است؛ کد دارایی را بررسی کنید.", ct);

        var journal = new FinanceJournal
        {
            CompanyId = companyId, Number = number, JournalDate = depreciationDate,
            FiscalPeriodId = period.Id, Status = FinanceJournalStatus.Draft,
            Description = $"استهلاک ماهانه دارایی {asset.AssetCode} - {asset.Name}",
            SourceModule = "Finance", SourceDocumentType = "FixedAssetDepreciation",
            SourceDocumentId = sourceId, CreatedByUserId = UserId, CreatedAtUtc = DateTime.UtcNow,
            TotalDebit = amount, TotalCredit = amount
        };

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        db.FinanceJournals.Add(journal);
        await db.SaveChangesAsync(ct);
        db.FinanceJournalLines.AddRange(
            new FinanceJournalLine
            {
                CompanyId = companyId, JournalId = journal.Id, LineNumber = 1, CostCenterId = asset.CostCenterId,
                AccountId = asset.DepreciationExpenseAccountId, Description = "هزینه استهلاک دارایی",
                Debit = amount, Credit = 0m, CurrencyCode = "IRR", ExchangeRate = 1m
            },
            new FinanceJournalLine
            {
                CompanyId = companyId, JournalId = journal.Id, LineNumber = 2, CostCenterId = asset.CostCenterId,
                AccountId = asset.AccumulatedDepreciationAccountId, Description = "استهلاک انباشته دارایی",
                Debit = 0m, Credit = amount, CurrencyCode = "IRR", ExchangeRate = 1m
            });
        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId, EntityType = nameof(FinanceFixedAsset), EntityId = asset.AssetCode,
            ActionKey = "DepreciationDraftCreated", NewValue = $"Journal={number};Amount={amount};JalaliDate={jalaliYear:0000}/{jalaliMonth:00}",
            UserId = UserId, OccurredAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        TempData["FinanceAssetNotice"] = $"پیش‌نویس استهلاک {amount:N0} ریالی ایجاد شد؛ پس از تأیید و ثبت قطعی سند، استهلاک انباشته دارایی به‌روزرسانی می‌شود.";
        return RedirectToPage();
    }

    private static bool TryParseJalali(string? value, out DateOnly date)
    {
        date = default;
        if (string.IsNullOrWhiteSpace(value)) return false;
        var normalized = value.Trim().Replace('-', '/').Replace('\\', '/')
            .Replace('۰', '0').Replace('۱', '1').Replace('۲', '2').Replace('۳', '3')
            .Replace('۴', '4').Replace('۵', '5').Replace('۶', '6').Replace('۷', '7')
            .Replace('۸', '8').Replace('۹', '9');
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

    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        Error = message;
        await LoadAsync(ct);
        return Page();
    }
}
