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

namespace SabaWorkPortal.Pages.Finance;

[Authorize]
public sealed class AssetMasterDataModel(
    PortalDbContext db,
    ICompanyScope companyScope,
    MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public GroupInput Group { get; set; } = new();
    [BindProperty] public DepreciationInput Depreciation { get; set; } = new();
    [BindProperty] public SubGroupInput SubGroup { get; set; } = new();
    [BindProperty] public LocationInput Location { get; set; } = new();
    [BindProperty] public PersonnelInput Personnel { get; set; } = new();
    [BindProperty] public LocationCodeLengthInput LocationCodeLengths { get; set; } = new();

    public bool CanManage { get; private set; }
    public string? Notice { get; private set; }
    public string? Error { get; private set; }
    public IReadOnlyList<SelectListItem> AccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AssetAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> AccumulatedAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> ExpenseAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> CostCenterOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> DetailAccountOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> ProjectOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> GroupOptions { get; private set; } = [];
    public IReadOnlyList<SelectListItem> DepreciationOptions { get; private set; } = [];
    public IReadOnlyList<GroupRow> Groups { get; private set; } = [];
    public IReadOnlyList<DepreciationRow> DepreciationTables { get; private set; } = [];
    public IReadOnlyList<SubGroupRow> SubGroups { get; private set; } = [];
    public IReadOnlyList<SelectListItem> ParentLocationOptions { get; private set; } = [];
    public IReadOnlyList<LocationRow> Locations { get; private set; } = [];
    public IReadOnlyList<PersonnelRow> PersonnelRows { get; private set; } = [];

    public sealed class GroupInput
    {
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        public int? AssetAccountId { get; set; }
        public int? CostCenterId { get; set; }
        public int? AssetFinancialAccountId { get; set; }
        public int? ProjectId { get; set; }
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed class DepreciationInput
    {
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        public FinanceDepreciationMethod Method { get; set; } = FinanceDepreciationMethod.StraightLine;
        [Range(typeof(decimal), "0", "100", ParseLimitsInInvariantCulture = true)] public decimal RatePercent { get; set; }
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed class SubGroupInput
    {
        [Range(1, int.MaxValue)] public int AssetGroupId { get; set; }
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        [Range(1, int.MaxValue)] public int DepreciationTableId { get; set; }
        [Range(1, int.MaxValue)] public int AssetAccountId { get; set; }
        [Range(1, int.MaxValue)] public int AccumulatedDepreciationAccountId { get; set; }
        [Range(1, int.MaxValue)] public int DepreciationExpenseAccountId { get; set; }
        public int? CostCenterId { get; set; }
        public int? ProjectId { get; set; }
        public int? AssetFinancialAccountId { get; set; }
        public int? AccumulatedDepreciationFinancialAccountId { get; set; }
        public int? AccumulatedDepreciationCostCenterId { get; set; }
        public int? AccumulatedDepreciationProjectId { get; set; }
        public int? DepreciationExpenseFinancialAccountId { get; set; }
        public int? DepreciationExpenseCostCenterId { get; set; }
        public int? DepreciationExpenseProjectId { get; set; }
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed record GroupRow(string Code, string Name, string? AssetAccountCode, string? CostCenterCode, bool IsActive);
    public sealed record DepreciationRow(string Code, string Name, FinanceDepreciationMethod Method, decimal RatePercent, bool IsActive);
    public sealed class LocationInput
    {
        [Range(0, int.MaxValue)] public int? ParentLocationId { get; set; }
        [Required, StringLength(8)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed class LocationCodeLengthInput
    {
        [Range(1, 8)] public int Level1Length { get; set; } = 8;
        [Range(1, 8)] public int Level2Length { get; set; } = 8;
        [Range(1, 8)] public int Level3Length { get; set; } = 8;
        [Range(1, 8)] public int Level4Length { get; set; } = 8;
    }
    public sealed class PersonnelInput
    {
        [Required, StringLength(32)] public string Code { get; set; } = "";
        [Required, StringLength(200)] public string Name { get; set; } = "";
        [StringLength(80)] public string? PersonnelNumber { get; set; }
        [StringLength(120)] public string? Department { get; set; }
        [StringLength(40)] public string? PhoneExtension { get; set; }
        [StringLength(500)] public string? Description { get; set; }
    }

    public sealed record LocationRow(int Id, string Code, string Name, int Level, string? ParentName, bool IsActive);
    public sealed record PersonnelRow(string Code, string Name, string? PersonnelNumber, string? Department, string? PhoneExtension, bool IsActive);
    public sealed record SubGroupRow(string GroupName, string Code, string Name, string DepreciationName,
        string AssetAccountCode, string AccumulatedAccountCode, string ExpenseAccountCode, bool IsActive);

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
        CanManage = await CanManageAsync(ct);

        var accounts = await db.FinanceAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && x.IsPosting)
            .OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.AccountType, x.Nature })
            .ToListAsync(ct);
        AccountOptions = accounts.Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();
        AssetAccountOptions = accounts.Where(x => x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Debit)
            .Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();
        AccumulatedAccountOptions = accounts.Where(x => x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Credit)
            .Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();
        ExpenseAccountOptions = accounts.Where(x => x.AccountType == FinanceAccountType.Expense)
            .Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();
        CostCenterOptions = await db.FinanceCostCenters.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive)
            .OrderBy(x => x.Code).Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToListAsync(ct);

        DetailAccountOptions = await db.FinanceDetailAccounts.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.IsActive && !x.RequiresReview)
            .OrderBy(x => x.Code).Select(x => new SelectListItem(x.Code + " - " + x.Name, x.Id.ToString())).ToListAsync(ct);
        ProjectOptions = await db.Projects.AsNoTracking()
            .Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Name).Select(x => new SelectListItem(x.Name, x.Id.ToString())).ToListAsync(ct);
        var groups = await db.FinanceAssetGroups.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).Select(x => new { x.Id, x.Code, x.Name, x.AssetAccountId, x.CostCenterId, x.IsActive }).ToListAsync(ct);
        var accountMap = accounts.ToDictionary(x => x.Id, x => x.Code);
        var costCenterMap = await db.FinanceCostCenters.AsNoTracking().Where(x => x.CompanyId == companyId)
            .ToDictionaryAsync(x => x.Id, x => x.Code, ct);
        Groups = groups.Select(x => new GroupRow(x.Code, x.Name,
            x.AssetAccountId is int accountId && accountMap.TryGetValue(accountId, out var code) ? code : null,
            x.CostCenterId is int centerId && costCenterMap.TryGetValue(centerId, out var centerCode) ? centerCode : null,
            x.IsActive)).ToArray();
        GroupOptions = groups.Where(x => x.IsActive).Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();

        var tables = await db.FinanceAssetDepreciationTables.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).Select(x => new { x.Id, x.Code, x.Name, x.Method, x.RatePercent, x.IsActive }).ToListAsync(ct);
        DepreciationTables = tables.Select(x => new DepreciationRow(x.Code, x.Name, x.Method, x.RatePercent, x.IsActive)).ToArray();
        DepreciationOptions = tables.Where(x => x.IsActive)
            .Select(x => new SelectListItem($"{x.Code} - {x.Name}", x.Id.ToString())).ToArray();

        var subGroups = await (
            from sub in db.FinanceAssetSubGroups.AsNoTracking()
            join assetGroup in db.FinanceAssetGroups.AsNoTracking()
                on new { sub.CompanyId, Id = sub.AssetGroupId } equals new { assetGroup.CompanyId, assetGroup.Id }
            join table in db.FinanceAssetDepreciationTables.AsNoTracking()
                on new { sub.CompanyId, Id = sub.DepreciationTableId } equals new { table.CompanyId, table.Id }
            join assetAccount in db.FinanceAccounts.AsNoTracking()
                on new { sub.CompanyId, Id = sub.AssetAccountId } equals new { assetAccount.CompanyId, assetAccount.Id }
            join accumulated in db.FinanceAccounts.AsNoTracking()
                on new { sub.CompanyId, Id = sub.AccumulatedDepreciationAccountId } equals new { accumulated.CompanyId, accumulated.Id }
            join expense in db.FinanceAccounts.AsNoTracking()
                on new { sub.CompanyId, Id = sub.DepreciationExpenseAccountId } equals new { expense.CompanyId, expense.Id }
            where sub.CompanyId == companyId
            orderby assetGroup.Code, sub.Code
            select new SubGroupRow(assetGroup.Name, sub.Code, sub.Name, table.Name,
                assetAccount.Code, accumulated.Code, expense.Code, sub.IsActive)
        ).Take(500).ToListAsync(ct);
        SubGroups = subGroups;
        var locations = await db.FinanceAssetLocations.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Level).ThenBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name, x.Level, x.ParentLocationId, x.IsActive }).ToListAsync(ct);
        var locationNames = locations.ToDictionary(x => x.Id, x => x.Name);
        Locations = locations.Select(x => new LocationRow(x.Id, x.Code, x.Name, x.Level,
            x.ParentLocationId is int parentId && locationNames.TryGetValue(parentId, out var parentName) ? parentName : null,
            x.IsActive)).ToArray();
        var codeLengths = await db.FinanceAssetLocationCodeLengths.AsNoTracking()
            .Where(x => x.CompanyId == companyId).ToDictionaryAsync(x => x.Level, x => x.Length, ct);
        LocationCodeLengths = new LocationCodeLengthInput
        {
            Level1Length = codeLengths.GetValueOrDefault(1, 8),
            Level2Length = codeLengths.GetValueOrDefault(2, 8),
            Level3Length = codeLengths.GetValueOrDefault(3, 8),
            Level4Length = codeLengths.GetValueOrDefault(4, 8)
        };        ParentLocationOptions = locations.Where(x => x.IsActive && x.Level < 4)
            .Select(x => new SelectListItem(new string('　', x.Level - 1) + x.Code + " - " + x.Name, x.Id.ToString())).ToArray();
        PersonnelRows = await db.FinanceAssetPersonnels.AsNoTracking().Where(x => x.CompanyId == companyId)
            .OrderBy(x => x.Code).Select(x => new PersonnelRow(x.Code, x.Name, x.PersonnelNumber, x.Department, x.PhoneExtension, x.IsActive))
            .Take(500).ToListAsync(ct);
    }

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct)) return Forbid();
        Notice = TempData["AssetMasterNotice"] as string;
        Error = TempData["AssetMasterError"] as string;
        await LoadAsync(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateGroupAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        Group.Code = (Group.Code ?? "").Trim().ToUpperInvariant();
        Group.Name = (Group.Name ?? "").Trim();
        if (await db.FinanceAssetGroups.AnyAsync(x => x.CompanyId == CompanyId && x.Code == Group.Code, ct))
            ModelState.AddModelError("Group.Code", "کد گروه دارایی تکراری است.");
        if (Group.AssetAccountId is int accountId && !await db.FinanceAccounts.AnyAsync(x =>
            x.CompanyId == CompanyId && x.Id == accountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Debit, ct))
            ModelState.AddModelError("Group.AssetAccountId", "حساب دارایی انتخاب‌شده معتبر نیست.");
        if (Group.AssetFinancialAccountId is int detailId && !await db.FinanceDetailAccounts.AnyAsync(x =>
            x.CompanyId == CompanyId && x.Id == detailId && x.IsActive && !x.RequiresReview, ct))
            ModelState.AddModelError("Group.AssetFinancialAccountId", "حساب تفصیلی گروه معتبر یا تأییدشده نیست.");
        if (Group.ProjectId is int groupProjectId && !await db.Projects.AnyAsync(x =>
            x.CompanyId == CompanyId && x.Id == groupProjectId, ct))
            ModelState.AddModelError("Group.ProjectId", "پروژه گروه در شرکت جاری وجود ندارد.");        if (Group.CostCenterId is int centerId && !await db.FinanceCostCenters.AnyAsync(x =>
            x.CompanyId == CompanyId && x.Id == centerId && x.IsActive, ct))
            ModelState.AddModelError("Group.CostCenterId", "مرکز هزینه انتخاب‌شده معتبر نیست.");
        if (!ModelState.IsValid) return await InvalidAsync("اطلاعات گروه دارایی معتبر نیست.", ct);

        db.FinanceAssetGroups.Add(new FinanceAssetGroup
        {
            CompanyId = CompanyId, Code = Group.Code, Name = Group.Name,
            AssetAccountId = Group.AssetAccountId, AssetFinancialAccountId = Group.AssetFinancialAccountId, CostCenterId = Group.CostCenterId, ProjectId = Group.ProjectId,
            Description = string.IsNullOrWhiteSpace(Group.Description) ? null : Group.Description.Trim()
        });
        await db.SaveChangesAsync(ct);
        TempData["AssetMasterNotice"] = "گروه دارایی با موفقیت ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateDepreciationAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        Depreciation.Code = (Depreciation.Code ?? "").Trim().ToUpperInvariant();
        Depreciation.Name = (Depreciation.Name ?? "").Trim();
        if (!Enum.IsDefined(Depreciation.Method) || Depreciation.Method == FinanceDepreciationMethod.UnitsOfProduction)
            ModelState.AddModelError("Depreciation.Method", "روش استهلاک انتخاب‌شده در این مرحله پشتیبانی نمی‌شود.");
        if (Depreciation.Method == FinanceDepreciationMethod.DecliningBalance && Depreciation.RatePercent <= 0)
            ModelState.AddModelError("Depreciation.RatePercent", "برای روش نزولی، نرخ باید بیشتر از صفر باشد.");
        if (await db.FinanceAssetDepreciationTables.AnyAsync(x => x.CompanyId == CompanyId && x.Code == Depreciation.Code, ct))
            ModelState.AddModelError("Depreciation.Code", "کد جدول استهلاک تکراری است.");
        if (!ModelState.IsValid) return await InvalidAsync("اطلاعات جدول استهلاک معتبر نیست.", ct);

        db.FinanceAssetDepreciationTables.Add(new FinanceAssetDepreciationTable
        {
            CompanyId = CompanyId, Code = Depreciation.Code, Name = Depreciation.Name,
            Method = Depreciation.Method, RatePercent = Depreciation.RatePercent,
            Description = string.IsNullOrWhiteSpace(Depreciation.Description) ? null : Depreciation.Description.Trim()
        });
        await db.SaveChangesAsync(ct);
        TempData["AssetMasterNotice"] = "جدول استهلاک با موفقیت ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateSubGroupAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        SubGroup.Code = (SubGroup.Code ?? "").Trim().ToUpperInvariant();
        SubGroup.Name = (SubGroup.Name ?? "").Trim();
        if (!await db.FinanceAssetGroups.AnyAsync(x => x.CompanyId == CompanyId && x.Id == SubGroup.AssetGroupId && x.IsActive, ct))
            ModelState.AddModelError("SubGroup.AssetGroupId", "گروه دارایی انتخاب‌شده معتبر نیست.");
        if (!await db.FinanceAssetDepreciationTables.AnyAsync(x => x.CompanyId == CompanyId && x.Id == SubGroup.DepreciationTableId && x.IsActive, ct))
            ModelState.AddModelError("SubGroup.DepreciationTableId", "جدول استهلاک انتخاب‌شده معتبر نیست.");
        if (await db.FinanceAssetSubGroups.AnyAsync(x => x.CompanyId == CompanyId
            && x.AssetGroupId == SubGroup.AssetGroupId && x.Code == SubGroup.Code, ct))
            ModelState.AddModelError("SubGroup.Code", "کد زیرگروه در این گروه تکراری است.");

        var assetAccount = await db.FinanceAccounts.SingleOrDefaultAsync(x => x.CompanyId == CompanyId
            && x.Id == SubGroup.AssetAccountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Debit, ct);
        var accumulated = await db.FinanceAccounts.SingleOrDefaultAsync(x => x.CompanyId == CompanyId
            && x.Id == SubGroup.AccumulatedDepreciationAccountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Asset && x.Nature == FinanceAccountNature.Credit, ct);
        var expense = await db.FinanceAccounts.SingleOrDefaultAsync(x => x.CompanyId == CompanyId
            && x.Id == SubGroup.DepreciationExpenseAccountId && x.IsActive && x.IsPosting
            && x.AccountType == FinanceAccountType.Expense, ct);
        if (assetAccount is null || accumulated is null || expense is null
            || new[] { SubGroup.AssetAccountId, SubGroup.AccumulatedDepreciationAccountId, SubGroup.DepreciationExpenseAccountId }.Distinct().Count() != 3)
            ModelState.AddModelError("SubGroup.AssetAccountId", "سه حساب معین دارایی، استهلاک انباشته و هزینه استهلاک باید معتبر و متفاوت باشند.");
        var subgroupDetailIds = new[] { SubGroup.AssetFinancialAccountId, SubGroup.AccumulatedDepreciationFinancialAccountId, SubGroup.DepreciationExpenseFinancialAccountId };
        foreach (var detailId in subgroupDetailIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct())
            if (!await db.FinanceDetailAccounts.AnyAsync(x => x.CompanyId == CompanyId && x.Id == detailId && x.IsActive && !x.RequiresReview, ct))
                ModelState.AddModelError("SubGroup.AssetFinancialAccountId", "یکی از حساب‌های تفصیلی زیرگروه معتبر نیست یا نیازمند بازبینی است.");
        var subgroupCostCenterIds = new[] { SubGroup.CostCenterId, SubGroup.AccumulatedDepreciationCostCenterId, SubGroup.DepreciationExpenseCostCenterId };
        foreach (var subgroupDimensionCenterId in subgroupCostCenterIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct())
            if (!await db.FinanceCostCenters.AnyAsync(x => x.CompanyId == CompanyId && x.Id == subgroupDimensionCenterId && x.IsActive, ct))
                ModelState.AddModelError("SubGroup.CostCenterId", "یکی از مراکز هزینه زیرگروه معتبر نیست.");
        var subgroupProjectIds = new[] { SubGroup.ProjectId, SubGroup.AccumulatedDepreciationProjectId, SubGroup.DepreciationExpenseProjectId };
        foreach (var subgroupDimensionProjectId in subgroupProjectIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct())
            if (!await db.Projects.AnyAsync(x => x.CompanyId == CompanyId && x.Id == subgroupDimensionProjectId, ct))
                ModelState.AddModelError("SubGroup.ProjectId", "یکی از پروژه‌های زیرگروه در شرکت جاری وجود ندارد.");        if (SubGroup.ProjectId is int subGroupProjectId && !await db.Projects.AnyAsync(x =>
            x.CompanyId == CompanyId && x.Id == subGroupProjectId, ct))
            ModelState.AddModelError("SubGroup.ProjectId", "پروژه زیرگروه در شرکت جاری وجود ندارد.");        if (SubGroup.CostCenterId is int centerId && !await db.FinanceCostCenters.AnyAsync(x =>
            x.CompanyId == CompanyId && x.Id == centerId && x.IsActive, ct))
            ModelState.AddModelError("SubGroup.CostCenterId", "مرکز هزینه انتخاب‌شده معتبر نیست.");
        if (!ModelState.IsValid) return await InvalidAsync("اطلاعات زیرگروه دارایی معتبر نیست.", ct);

        db.FinanceAssetSubGroups.Add(new FinanceAssetSubGroup
        {
            CompanyId = CompanyId, AssetGroupId = SubGroup.AssetGroupId, Code = SubGroup.Code, Name = SubGroup.Name,
            DepreciationTableId = SubGroup.DepreciationTableId, AssetAccountId = assetAccount!.Id,
            AccumulatedDepreciationAccountId = accumulated!.Id, DepreciationExpenseAccountId = expense!.Id,
            CostCenterId = SubGroup.CostCenterId, ProjectId = SubGroup.ProjectId, AssetFinancialAccountId = SubGroup.AssetFinancialAccountId, AccumulatedDepreciationFinancialAccountId = SubGroup.AccumulatedDepreciationFinancialAccountId, AccumulatedDepreciationCostCenterId = SubGroup.AccumulatedDepreciationCostCenterId, AccumulatedDepreciationProjectId = SubGroup.AccumulatedDepreciationProjectId, DepreciationExpenseFinancialAccountId = SubGroup.DepreciationExpenseFinancialAccountId, DepreciationExpenseCostCenterId = SubGroup.DepreciationExpenseCostCenterId, DepreciationExpenseProjectId = SubGroup.DepreciationExpenseProjectId,
            Description = string.IsNullOrWhiteSpace(SubGroup.Description) ? null : SubGroup.Description.Trim()
        });
        await db.SaveChangesAsync(ct);
        TempData["AssetMasterNotice"] = "زیرگروه دارایی با موفقیت ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostSaveLocationCodeLengthsAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        if (!ModelState.IsValid) return await InvalidAsync("طول کد سطوح مکان معتبر نیست.", ct);
        var values = new[] { LocationCodeLengths.Level1Length, LocationCodeLengths.Level2Length,
            LocationCodeLengths.Level3Length, LocationCodeLengths.Level4Length };
        for (var level = 1; level <= 4; level++)
        {
            var maxExisting = await db.FinanceAssetLocations.AsNoTracking()
                .Where(x => x.CompanyId == CompanyId && x.Level == level)
                .Select(x => (int?)x.Code.Length).MaxAsync(ct) ?? 0;
            if (values[level - 1] < maxExisting)
                ModelState.AddModelError(nameof(LocationCodeLengths), $"طول سطح {level} از کدهای ثبت‌شده کوتاه‌تر است.");
        }
        if (!ModelState.IsValid) return await InvalidAsync("طول کدها با مکان‌های موجود سازگار نیست.", ct);
        for (var level = 1; level <= 4; level++)
        {
            var setting = await db.FinanceAssetLocationCodeLengths.SingleOrDefaultAsync(x =>
                x.CompanyId == CompanyId && x.Level == level, ct);
            if (setting is null)
                db.FinanceAssetLocationCodeLengths.Add(new FinanceAssetLocationCodeLength
                { CompanyId = CompanyId, Level = level, Length = values[level - 1] });
            else setting.Length = values[level - 1];
        }
        await db.SaveChangesAsync(ct);
        TempData["AssetMasterNotice"] = "طول کد سطوح مکان ذخیره شد.";
        return RedirectToPage();
    }
    public async Task<IActionResult> OnPostCreateLocationAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        Location.Code = (Location.Code ?? "").Trim().ToUpperInvariant();
        Location.Name = (Location.Name ?? "").Trim();
        FinanceAssetLocation? parent = null;
        if (Location.ParentLocationId is int parentId)
        {
            parent = await db.FinanceAssetLocations.SingleOrDefaultAsync(x =>
                x.CompanyId == CompanyId && x.Id == parentId && x.IsActive, ct);
            if (parent is null || parent.Level >= 4)
                ModelState.AddModelError("Location.ParentLocationId", "سطح مکان انتخاب‌شده معتبر نیست؛ حداکثر چهار سطح مجاز است.");
        }
        var targetLevel = parent is null ? 1 : parent.Level + 1;
        var configuredLength = await db.FinanceAssetLocationCodeLengths.AsNoTracking()
            .Where(x => x.CompanyId == CompanyId && x.Level == targetLevel)
            .Select(x => (int?)x.Length).SingleOrDefaultAsync(ct) ?? 8;
        if (!FinanceAssetLocationHierarchy.IsCodeLengthValid(Location.Code, configuredLength))
            ModelState.AddModelError("Location.Code", $"کد مکان در سطح {targetLevel} حداکثر {configuredLength} نویسه است.");        if (await db.FinanceAssetLocations.AnyAsync(x => x.CompanyId == CompanyId && x.Code == Location.Code, ct))
            ModelState.AddModelError("Location.Code", "کد مکان در این شرکت تکراری است.");
        if (!ModelState.IsValid) return await InvalidAsync("اطلاعات مکان معتبر نیست.", ct);

        var segments = FinanceAssetLocationHierarchy.Create(Location.Code, parent?.Level,
            parent?.C1, parent?.C2, parent?.C3);
        var entity = new FinanceAssetLocation
        {
            CompanyId = CompanyId, ParentLocationId = parent?.Id, Code = Location.Code, Name = Location.Name,
            Level = segments.Level, C1 = segments.C1, C2 = segments.C2, C3 = segments.C3, C4 = segments.C4,
            Description = string.IsNullOrWhiteSpace(Location.Description) ? null : Location.Description.Trim()
        };
        db.FinanceAssetLocations.Add(entity);
        await db.SaveChangesAsync(ct);
        TempData["AssetMasterNotice"] = "مکان دارایی ثبت شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreatePersonnelAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Finance", ct) || !await CanManageAsync(ct)) return Forbid();
        Personnel.Code = (Personnel.Code ?? "").Trim().ToUpperInvariant();
        Personnel.Name = (Personnel.Name ?? "").Trim();
        Personnel.PersonnelNumber = string.IsNullOrWhiteSpace(Personnel.PersonnelNumber) ? null : Personnel.PersonnelNumber.Trim();
        Personnel.Department = string.IsNullOrWhiteSpace(Personnel.Department) ? null : Personnel.Department.Trim();
        Personnel.PhoneExtension = string.IsNullOrWhiteSpace(Personnel.PhoneExtension) ? null : Personnel.PhoneExtension.Trim();
        if (await db.FinanceAssetPersonnels.AnyAsync(x => x.CompanyId == CompanyId && x.Code == Personnel.Code, ct))
            ModelState.AddModelError("Personnel.Code", "کد مسئول دارایی تکراری است.");
        if (Personnel.PersonnelNumber is not null && await db.FinanceAssetPersonnels.AnyAsync(x =>
            x.CompanyId == CompanyId && x.PersonnelNumber == Personnel.PersonnelNumber, ct))
            ModelState.AddModelError("Personnel.PersonnelNumber", "شماره پرسنلی تکراری است.");
        if (!ModelState.IsValid) return await InvalidAsync("اطلاعات مسئول دارایی معتبر نیست.", ct);

        db.FinanceAssetPersonnels.Add(new FinanceAssetPersonnel
        {
            CompanyId = CompanyId, Code = Personnel.Code, Name = Personnel.Name,
            PersonnelNumber = Personnel.PersonnelNumber, Department = Personnel.Department,
            PhoneExtension = Personnel.PhoneExtension,
            Description = string.IsNullOrWhiteSpace(Personnel.Description) ? null : Personnel.Description.Trim()
        });
        await db.SaveChangesAsync(ct);
        TempData["AssetMasterNotice"] = "مسئول دارایی ثبت شد.";
        return RedirectToPage();
    }
    private async Task<IActionResult> InvalidAsync(string message, CancellationToken ct)
    {
        Error = message;
        await LoadAsync(ct);
        return Page();
    }
}
