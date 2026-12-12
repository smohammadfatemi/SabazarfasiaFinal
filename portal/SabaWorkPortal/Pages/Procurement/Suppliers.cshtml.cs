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
    [BindProperty] public int? SupplierId { get; set; }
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

    public async Task<IActionResult> OnGetAsync(int? id)
    {
        var role = await RoleAsync();
        if (!(User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "FinanceManager" or "ProcurementManager" or "ProductionManager" or "WarehouseStaff"))
            return Forbid();
        CanManage = User.IsInRole("SuperAdmin") || role is "CompanyAdmin" or "WarehouseManager" or "FinanceManager" or "ProcurementManager";
        Notice = TempData["ProcurementNotice"] as string;
        if (id.HasValue)
        {
            if (!CanManage) return Forbid();
            var supplier = await db.ProcurementSuppliers.SingleOrDefaultAsync(x => x.Id == id.Value && x.CompanyId == CompanyId);
            if (supplier is null) return NotFound();
            SupplierId = supplier.Id;
            SupplierCode = supplier.SupplierCode;
            LegalName = supplier.LegalName;
            NationalId = supplier.NationalId;
            EconomicCode = supplier.EconomicCode;
            ContactName = supplier.ContactName;
            Phone = supplier.Phone;
            Email = supplier.Email;
            Address = supplier.Address;
            PaymentTerms = supplier.PaymentTerms;
        }
        await LoadAsync();
        return Page();
    }

    public async Task<IActionResult> OnPostCreateAsync()
    {
        if (!await CanManageAsync()) return Forbid();
        SupplierCode = (SupplierCode ?? "").Trim().ToUpperInvariant();
        LegalName = (LegalName ?? "").Trim();
        NationalId = Clean(NationalId, 32);
        EconomicCode = Clean(EconomicCode, 32);
        ContactName = Clean(ContactName, 160);
        Phone = Clean(Phone, 40);
        Email = Clean(Email, 160);
        Address = Clean(Address, 1000);
        PaymentTerms = Clean(PaymentTerms, 1000);

        if (CompanyId <= 0 || SupplierCode.Length is < 2 or > 40 || LegalName.Length is < 2 or > 200 ||
            (NationalId?.Length ?? 0) > 32 || (EconomicCode?.Length ?? 0) > 32)
            return await InvalidAsync("Enter a valid supplier code and legal name.");
        if (!string.IsNullOrWhiteSpace(Email) && !System.Net.Mail.MailAddress.TryCreate(Email, out _))
            return await InvalidAsync("Enter a valid email address.");
        if (!string.IsNullOrWhiteSpace(NationalId) &&
            await db.ProcurementSuppliers.AnyAsync(x => x.CompanyId == CompanyId && x.NationalId == NationalId && x.Id != (SupplierId ?? 0)))
            return await InvalidAsync("National identifier already exists in this company.");
        if (await db.ProcurementSuppliers.AnyAsync(x => x.CompanyId == CompanyId && x.SupplierCode == SupplierCode && x.Id != (SupplierId ?? 0)))
            return await InvalidAsync("Supplier code already exists in this company.");

        if (SupplierId.HasValue)
        {
            var existing = await db.ProcurementSuppliers.SingleOrDefaultAsync(x => x.Id == SupplierId.Value && x.CompanyId == CompanyId);
            if (existing is null) return NotFound();
            existing.SupplierCode = SupplierCode;
            existing.LegalName = LegalName;
            existing.NationalId = NationalId;
            existing.EconomicCode = EconomicCode;
            existing.ContactName = ContactName;
            existing.Phone = Phone;
            existing.Email = Email;
            existing.Address = Address;
            existing.PaymentTerms = PaymentTerms;
            await db.SaveChangesAsync();
            TempData["ProcurementNotice"] = "Supplier details updated.";
            return RedirectToPage();
        }

        var supplier = new ProcurementSupplier {
            SupplierCode = SupplierCode, LegalName = LegalName, NationalId = NationalId,
            EconomicCode = EconomicCode, ContactName = ContactName, Phone = Phone,
            Email = Email, Address = Address, PaymentTerms = PaymentTerms, CreatedByUserId = UserId
        };
        db.ProcurementSuppliers.Add(supplier);
        await db.SaveChangesAsync();
        TempData["ProcurementNotice"] = "Supplier registered successfully.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostToggleAsync(int id)
    {
        if (!await CanManageAsync()) return Forbid();
        var supplier = await db.ProcurementSuppliers.SingleOrDefaultAsync(x => x.Id == id && x.CompanyId == CompanyId);
        if (supplier is null) return NotFound();
        supplier.IsActive = !supplier.IsActive;
        await db.SaveChangesAsync();
        TempData["ProcurementNotice"] = supplier.IsActive ? "Supplier activated." : "Supplier deactivated.";
        return RedirectToPage();
    }

    private async Task<IActionResult> InvalidAsync(string message)
    {
        ModelState.AddModelError(string.Empty, message);
        CanManage = await CanManageAsync();
        await LoadAsync();
        return Page();
    }

    private async Task LoadAsync() => Suppliers = await db.ProcurementSuppliers.AsNoTracking().OrderBy(x => x.SupplierCode).ToListAsync();
    private static string? Clean(string? value, int max) { var s = value?.Trim(); return string.IsNullOrEmpty(s) ? null : s[..Math.Min(s.Length, max)]; }
}