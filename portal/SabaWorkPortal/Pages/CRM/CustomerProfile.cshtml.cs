using System.Security.Claims;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Pages.CRM;

[Authorize]
public sealed class CustomerProfileModel(PortalDbContext db) : PageModel
{
    [BindProperty(SupportsGet = true)]
    public int CustomerId { get; set; }

    public CrmCustomer Customer { get; private set; } = null!;

    [BindProperty]
    public CrmCustomerProfile Profile { get; set; } = new();

    [TempData]
    public string? Notice { get; set; }

    private string UserId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "";

    public async Task<IActionResult> OnGetAsync(int customerId)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (customerId <= 0) return RedirectToPage("/CRM/Customers");
        CustomerId = customerId;
        var customer = await db.CrmCustomers.AsNoTracking().SingleOrDefaultAsync(x => x.Id == customerId);
        if (customer is null) return NotFound();
        Customer = customer;
        Profile = await db.CrmCustomerProfiles.SingleOrDefaultAsync(x => x.CustomerId == customerId)
            ?? new CrmCustomerProfile { CustomerId = customerId };
        return Page();
    }

    public async Task<IActionResult> OnPostSaveAsync(int customerId)
    {
        if (string.IsNullOrWhiteSpace(UserId)) return Challenge();
        if (db.CurrentCompanyId is null) return Forbid();
        if (customerId <= 0) return RedirectToPage("/CRM/Customers");
        CustomerId = customerId;
        var customer = await db.CrmCustomers.SingleOrDefaultAsync(x => x.Id == customerId);
        if (customer is null) return NotFound();
        Customer = customer;

        Profile.CustomerId = customerId;
        Profile.CompanyId = db.CurrentCompanyId.Value;
        Profile.UpdatedAtUtc = DateTime.UtcNow;
        if (!IsValid(Profile))
        {
            ModelState.AddModelError(string.Empty, "اطلاعات واردشده معتبر نیست یا از طول مجاز بیشتر است.");
            return Page();
        }

        var current = await db.CrmCustomerProfiles.SingleOrDefaultAsync(x => x.CustomerId == customerId);
        if (current is null)
        {
            db.CrmCustomerProfiles.Add(Profile);
        }
        else
        {
            Copy(Profile, current);
            current.UpdatedAtUtc = DateTime.UtcNow;
        }
        await db.SaveChangesAsync();
        Notice = "اطلاعات تکمیلی مشتری ذخیره شد.";
        return RedirectToPage(new { customerId });
    }

    private static bool IsValid(CrmCustomerProfile p)
    {
        static bool Length(string? value, int max) => value is null || value.Length <= max;
        static bool Email(string? value) => string.IsNullOrWhiteSpace(value)
            || (value.Length <= 255 && Regex.IsMatch(value, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"));
        return Length(p.Mobile,255) && Length(p.Fax,64) && Length(p.Website,255)
            && Length(p.AddressLine1,1024) && Length(p.AddressLine2,1024) && Length(p.PostalCode,32)
            && Length(p.Country,64) && Length(p.Province,32) && Length(p.City,32) && Length(p.Township,32)
            && Length(p.Zone,32) && Length(p.EconomicCode,64) && Length(p.RegistrationCode,64)
            && Length(p.ManufacturerNumber,64) && Length(p.WhatsApp,64) && Length(p.Telegram,255)
            && Length(p.LinkedIn,255) && Length(p.Facebook,255) && Length(p.Instagram,255)
            && Length(p.TaxProvinceCode,8) && Length(p.TaxTownshipCode,8) && Length(p.TaxCityCode,8)
            && Length(p.TaxValidationCode,64) && Length(p.TaxBranchCode,10)
            && Email(p.CeoEmail) && Email(p.FinanceEmail) && Email(p.SalesEmail);
    }

    private static void Copy(CrmCustomerProfile source, CrmCustomerProfile target)
    {
        target.Mobile = source.Mobile;
        target.Fax = source.Fax;
        target.Website = source.Website;
        target.AddressLine1 = source.AddressLine1;
        target.AddressLine2 = source.AddressLine2;
        target.PostalCode = source.PostalCode;
        target.Country = source.Country;
        target.Province = source.Province;
        target.City = source.City;
        target.Township = source.Township;
        target.Zone = source.Zone;
        target.EconomicCode = source.EconomicCode;
        target.RegistrationCode = source.RegistrationCode;
        target.ManufacturerNumber = source.ManufacturerNumber;
        target.CeoEmail = source.CeoEmail;
        target.FinanceEmail = source.FinanceEmail;
        target.SalesEmail = source.SalesEmail;
        target.WhatsApp = source.WhatsApp;
        target.Telegram = source.Telegram;
        target.LinkedIn = source.LinkedIn;
        target.Facebook = source.Facebook;
        target.Instagram = source.Instagram;
        target.TaxMainTypeCode = source.TaxMainTypeCode;
        target.TaxSecondaryTypeCode = source.TaxSecondaryTypeCode;
        target.TaxProvinceCode = source.TaxProvinceCode;
        target.TaxTownshipCode = source.TaxTownshipCode;
        target.TaxCityCode = source.TaxCityCode;
        target.TaxValidationCode = source.TaxValidationCode;
        target.TaxBranchCode = source.TaxBranchCode;
    }
}
