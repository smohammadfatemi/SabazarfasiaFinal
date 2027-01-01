using System.ComponentModel.DataAnnotations;
using System.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;

namespace SabaWorkPortal.Pages.ForeignTrade;

[Authorize]
public sealed class CustomsLinesModel(PortalDbContext db, MenuPermissionService menuPermissions) : PageModel
{
    [BindProperty] public LineInput Input { get; set; } = new();
    public int DeclarationId { get; private set; }
    public string DeclarationNumber { get; private set; } = "";
    public IReadOnlyList<ForeignCustomsDeclarationLine> Lines { get; private set; } = [];

    public sealed class LineInput
    {
        [Range(1, int.MaxValue)] public int DeclarationId { get; set; }
        [Required, StringLength(12, MinimumLength = 6)] public string HsCode { get; set; } = "";
        [Required, StringLength(500)] public string GoodsDescription { get; set; } = "";
        [Required, StringLength(100)] public string CountryOfOrigin { get; set; } = "";
        [Range(typeof(decimal), "0.0001", "999999999", ParseLimitsInInvariantCulture = true)] public decimal Quantity { get; set; }
        [Range(1, int.MaxValue)] public int PackageCount { get; set; } = 1;
        [Required, StringLength(30)] public string Unit { get; set; } = "";
        [Range(typeof(decimal), "0", "999999999", ParseLimitsInInvariantCulture = true)] public decimal NetWeightKg { get; set; }
        [Range(typeof(decimal), "0", "999999999", ParseLimitsInInvariantCulture = true)] public decimal GrossWeightKg { get; set; }
        [Range(typeof(decimal), "0", "999999999999", ParseLimitsInInvariantCulture = true)] public decimal DeclaredValue { get; set; }
        [Required, StringLength(3, MinimumLength = 3)] public string CurrencyCode { get; set; } = "USD";
        [StringLength(1000)] public string Notes { get; set; } = "";
    }

    public async Task<IActionResult> OnGetAsync(int declarationId, CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();
        var declaration = await db.ForeignCustomsDeclarations.AsNoTracking()
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == declarationId, ct);
        if (declaration is null) return NotFound();
        await LoadAsync(companyId, declaration, ct);
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync(CancellationToken ct)
    {
        if (!await menuPermissions.CanAccessAsync(User, "Sales", ct)) return Forbid();
        if (db.CurrentCompanyId is not int companyId || companyId <= 0) return Forbid();

        Input.HsCode = (Input.HsCode ?? "").Trim();
        Input.GoodsDescription = (Input.GoodsDescription ?? "").Trim();
        Input.CountryOfOrigin = (Input.CountryOfOrigin ?? "").Trim();
        Input.Unit = (Input.Unit ?? "").Trim();
        Input.CurrencyCode = (Input.CurrencyCode ?? "").Trim().ToUpperInvariant();
        Input.Notes = (Input.Notes ?? "").Trim();

        var declaration = await db.ForeignCustomsDeclarations
            .FirstOrDefaultAsync(x => x.CompanyId == companyId && x.Id == Input.DeclarationId, ct);
        if (declaration is null) return NotFound();

        if (declaration.Status != ForeignCustomsDeclarationStatus.Draft &&
            declaration.Status != ForeignCustomsDeclarationStatus.NeedsCorrection)
            ModelState.AddModelError("", "\u0627\u06cc\u0646 \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u062f\u0631 \u0648\u0636\u0639\u06cc\u062a \u0642\u0627\u0628\u0644 \u0648\u06cc\u0631\u0627\u06cc\u0634 \u0646\u06cc\u0633\u062a.");
        if (Input.GrossWeightKg < Input.NetWeightKg)
            ModelState.AddModelError(nameof(Input.GrossWeightKg), "\u0648\u0632\u0646 \u062e\u0627\u0644\u0635 \u0646\u0645\u06cc\u200c\u062a\u0648\u0627\u0646\u062f \u0627\u0632 \u0648\u0632\u0646 \u0646\u0627\u062e\u0627\u0644\u0635 \u0628\u06cc\u0634\u062a\u0631 \u0628\u0627\u0634\u062f.");
        if (Input.CurrencyCode.Length != 3 || !Input.CurrencyCode.All(char.IsLetter))
            ModelState.AddModelError(nameof(Input.CurrencyCode), "\u06a9\u062f \u0627\u0631\u0632 \u0628\u0627\u06cc\u062f \u0633\u0647 \u062d\u0631\u0641 \u0627\u0646\u06af\u0644\u06cc\u0633\u06cc \u0628\u0627\u0634\u062f.");

        var existingCurrency = await db.ForeignCustomsDeclarationLines.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.ForeignCustomsDeclarationId == declaration.Id)
            .Select(x => x.CurrencyCode).Distinct().Take(2).ToListAsync(ct);
        if (existingCurrency.Count > 0 &&
            !string.Equals(existingCurrency[0], Input.CurrencyCode, StringComparison.OrdinalIgnoreCase))
            ModelState.AddModelError(nameof(Input.CurrencyCode),
                "\u0627\u0631\u0632 \u0627\u0642\u0644\u0627\u0645 \u06cc\u06a9 \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u0628\u0627\u06cc\u062f \u06cc\u06a9\u0633\u0627\u0646 \u0628\u0627\u0634\u062f. \u0628\u0631\u0627\u06cc \u0627\u0631\u0632 \u0645\u062a\u0641\u0627\u0648\u062a\u060c \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u062c\u062f\u0627\u06af\u0627\u0646\u0647 \u062b\u0628\u062a \u06a9\u0646\u06cc\u062f.");

        if (!ModelState.IsValid)
        {
            await LoadAsync(companyId, declaration, ct);
            return Page();
        }

        await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var currentLines = await db.ForeignCustomsDeclarationLines
            .Where(x => x.CompanyId == companyId && x.ForeignCustomsDeclarationId == declaration.Id)
            .OrderBy(x => x.LineNumber).ToListAsync(ct);

        if (currentLines.Count > 0 &&
            currentLines.Any(x => !string.Equals(x.CurrencyCode, Input.CurrencyCode, StringComparison.OrdinalIgnoreCase)))
        {
            ModelState.AddModelError(nameof(Input.CurrencyCode),
                "\u0627\u0631\u0632 \u0627\u0642\u0644\u0627\u0645 \u0627\u0638\u0647\u0627\u0631\u0646\u0627\u0645\u0647 \u062f\u0631 \u0647\u0645\u0632\u0645\u0627\u0646 \u062b\u0628\u062a \u062a\u063a\u06cc\u06cc\u0631 \u06a9\u0631\u062f\u0647 \u0627\u0633\u062a.");
            await transaction.RollbackAsync(ct);
            await LoadAsync(companyId, declaration, ct);
            return Page();
        }

        var line = new ForeignCustomsDeclarationLine
        {
            CompanyId = companyId,
            ForeignCustomsDeclarationId = declaration.Id,
            LineNumber = (currentLines.LastOrDefault()?.LineNumber ?? 0) + 1,
            HsCode = Input.HsCode,
            GoodsDescription = Input.GoodsDescription,
            CountryOfOrigin = Input.CountryOfOrigin,
            Quantity = Input.Quantity,
            PackageCount = Input.PackageCount,
            Unit = Input.Unit,
            NetWeightKg = Input.NetWeightKg,
            GrossWeightKg = Input.GrossWeightKg,
            DeclaredValue = Input.DeclaredValue,
            CurrencyCode = Input.CurrencyCode,
            Notes = Input.Notes,
            CreatedAtUtc = DateTime.UtcNow
        };
        db.ForeignCustomsDeclarationLines.Add(line);

        var allLines = currentLines.Append(line).ToArray();
        declaration.DeclaredValue = allLines.Sum(x => x.DeclaredValue);
        declaration.DeclaredValueCurrencyCode = Input.CurrencyCode;
        declaration.NetWeightKg = allLines.Sum(x => x.NetWeightKg);
        declaration.GrossWeightKg = allLines.Sum(x => x.GrossWeightKg);
        declaration.PackageCount = allLines.Sum(x => x.PackageCount);
        if (currentLines.Count == 0)
        {
            declaration.HsCode = line.HsCode;
            declaration.GoodsDescription = line.GoodsDescription;
            declaration.CountryOfOrigin = line.CountryOfOrigin;
        }
        declaration.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return RedirectToPage(new { declarationId = declaration.Id });
    }

    private async Task LoadAsync(int companyId, ForeignCustomsDeclaration declaration, CancellationToken ct)
    {
        DeclarationId = declaration.Id;
        DeclarationNumber = declaration.DeclarationNumber;
        Input.DeclarationId = declaration.Id;
        Lines = await db.ForeignCustomsDeclarationLines.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.ForeignCustomsDeclarationId == declaration.Id)
            .OrderBy(x => x.LineNumber).ToListAsync(ct);
    }
}
