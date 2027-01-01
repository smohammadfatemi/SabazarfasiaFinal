namespace SabaWorkPortal.Models;

/// <summary>
/// Extended CRM customer master data mapped from verified Tadbir customer and tax fields.
/// Unresolved Tadbir status/financial codes are deliberately not interpreted here.
/// </summary>
public sealed class CrmCustomerProfile
{
    public int CompanyId { get; set; }
    public int CustomerId { get; set; }
    public string Mobile { get; set; } = "";
    public string Fax { get; set; } = "";
    public string Website { get; set; } = "";
    public string AddressLine1 { get; set; } = "";
    public string AddressLine2 { get; set; } = "";
    public string PostalCode { get; set; } = "";
    public string Country { get; set; } = "";
    public string Province { get; set; } = "";
    public string City { get; set; } = "";
    public string Township { get; set; } = "";
    public string Zone { get; set; } = "";
    public string EconomicCode { get; set; } = "";
    public string RegistrationCode { get; set; } = "";
    /// <summary>Buyer national identifier, entered only from verified customer records.</summary>
    public string BuyerNationalId { get; set; } = "";
    public string ManufacturerNumber { get; set; } = "";
    public string CeoEmail { get; set; } = "";
    public string FinanceEmail { get; set; } = "";
    public string SalesEmail { get; set; } = "";
    public string WhatsApp { get; set; } = "";
    public string Telegram { get; set; } = "";
    public string LinkedIn { get; set; } = "";
    public string Facebook { get; set; } = "";
    public string Instagram { get; set; } = "";
    public int? TaxMainTypeCode { get; set; }
    public int? TaxSecondaryTypeCode { get; set; }
    public string TaxProvinceCode { get; set; } = "";
    public string TaxTownshipCode { get; set; } = "";
    public string TaxCityCode { get; set; } = "";
    public string TaxValidationCode { get; set; } = "";
    public string TaxBranchCode { get; set; } = "";
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
}
