using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.Procurement;

[Authorize]
public sealed class SuppliersModel(PortalDbContext db) : PageModel
{
    public IReadOnlyList<ProcurementSupplier> Suppliers { get; private set; } = [];
    public bool CanManage { get; private set; }
    public string? Notice { get; private set; }
    [BindProperty] public string SupplierCode { get; set; } = "";
    [BindProperty] public string LegalName { get; set; } = "";
    [BindProperty] public string? NationalId { get; set; }
    [BindProperty] public string? EconomicCode { get; set; }
    [BindProperty] public string? ContactName { get; set; }
    [BindProperty] public string? Phone { get; set; }
    [BindProperty] public string? Email { get; set; }
    [BindProperty] public string? Address { get; set; }
    [BindProperty] public string? PaymentTerms { get; set; }
    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";
    private int CompanyId => db.CurrentCompanyId ?? 0;

    private async Task<string?> RoleAsync() => CompanyId <= 0 || UserId.Length == 0 ? null :
        await db.CompanyMemberships.AsNoTracking().Where(x => x.CompanyId == CompanyId && x.UserId == UserId && x.IsActive).Select(x => x.Role).FirstOrDefaultAsync();

    private async Task<bool> CanManageAsync()
    {
        var role = await RoleAsync();
        return User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "FinanceManager" or "ProcurementManager";
    }

    public async Task<IActionResult> OnGetAsync()
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "FinanceManager" or "ProcurementManager" or "ProductionManager" or "WarehouseStaff"))
            return Forbid();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "FinanceManager" or "ProcurementManager";
        Notice = TempData["ProcurementNotice"] as string;
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        SupplierCode = (SupplierCode ?? "").Trim().ToUpperInvariant();
        LegalName = (LegalName ?? "").Trim();
        if (CompanyId <= 0 || SupplierCode.Length is < 2 or > 40 || LegalName.Length is < 2 or > 200 ||
            (NationalId?.Trim().Length ?? 0) > 32 || (EconomicCode?.Trim().Length ?? 0) > 32)
            return await InvalidAsync("Enter a valid supplier code and legal name.");
        if (Email is not null && !System.Net.Mail.MailAddress.TryCreate(Email, out _)) return await InvalidAsync("Enter a valid email address.");
        if (!string.IsNullOrWhiteSpace(NationalId) && await db.ProcurementSuppliers.AnyAsync(x => x.NationalId == NationalId.Trim())) return await InvalidAsync("National identifier already exists in this company.");
        if (await db.ProcurementSuppliers.AnyAsync(x => x.SupplierCode == SupplierCode))
            return await InvalidAsync("Supplier code already exists in this company.");
        var supplier = new ProcurementSupplier {
            SupplierCode = SupplierCode, LegalName = LegalName,
            NationalId = Clean(NationalId,32), EconomicCode = Clean(EconomicCode,32),
            ContactName = Clean(ContactName,160), Phone = Clean(Phone,40),
            Email = Clean(Email,160), Address = Clean(Address,1000),
            PaymentTerms = Clean(PaymentTerms,1000), CreatedByUserId = UserId
        };
        db.ProcurementSuppliers.Add(supplier);
        await db.SaveChangesAsync();
        TempData["ProcurementNotice"] = "Supplier registered successfully.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!await CanManageAsync()) return Forbid();
        var supplier = await db.ProcurementSuppliers.SingleOrDefaultAsync(x => x.Id == id);
        if (supplier is null) return NotFound();
        supplier.IsActive = !supplier.IsActive;
        await db.SaveChangesAsync();
        TempData["ProcurementNotice"] = supplier.IsActive ? "Supplier activated." : "Supplier deactivated.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty,message);
        await LoadAsync();
        return Page();
    }
    private async Task LoadAsync() => Suppliers = await db.ProcurementSuppliers.AsNoTracking().OrderBy(x => x.SupplierCode).ToListAsync();
    private static string? Clean(string? value,int max) { var s=value?.Trim(); return string.IsNullOrEmpty(s)?null:s[..Math.Min(s.Length,max)]; }
}