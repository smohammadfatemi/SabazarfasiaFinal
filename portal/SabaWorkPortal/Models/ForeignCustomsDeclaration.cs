using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum ForeignCustomsDeclarationStatus
{
    Draft,
    Submitted,
    UnderReview,
    NeedsCorrection,
    Cleared,
    Cancelled
}

/// <summary>
/// Customs declaration linked to an export contract and constrained to the same company.
/// </summary>
public sealed class ForeignCustomsDeclaration
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ForeignExportOrderId { get; set; }

    [MaxLength(50)] public string DeclarationNumber { get; set; } = "";
    [MaxLength(50)] public string? CustomsSerialNumber { get; set; }
    [MaxLength(12)] public string HsCode { get; set; } = "";
    [MaxLength(500)] public string GoodsDescription { get; set; } = "";
    [MaxLength(120)] public string CustomsOffice { get; set; } = "";
    [MaxLength(100)] public string CountryOfOrigin { get; set; } = "";

    public decimal DeclaredValue { get; set; }
    [MaxLength(3)] public string DeclaredValueCurrencyCode { get; set; } = "";
    public decimal NetWeightKg { get; set; }
    public decimal GrossWeightKg { get; set; }
    public int PackageCount { get; set; }
    public ForeignCustomsDeclarationStatus Status { get; set; } = ForeignCustomsDeclarationStatus.Draft;

    public DateTime? SubmittedAtUtc { get; set; }
    public DateTime? ClearedAtUtc { get; set; }
    [MaxLength(2000)] public string PermitReferences { get; set; } = "";
    [MaxLength(2000)] public string Notes { get; set; } = "";

    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public byte[] RowVersion { get; set; } = [];

    public ForeignExportOrder? ExportOrder { get; set; }
}
