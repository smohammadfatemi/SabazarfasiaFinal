using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

/// <summary>A commodity line within a customs declaration; declaration totals are rolled up from these lines.</summary>
public sealed class ForeignCustomsDeclarationLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int ForeignCustomsDeclarationId { get; set; }
    public int LineNumber { get; set; }
    [Required, MaxLength(12)] public string HsCode { get; set; } = "";
    [Required, MaxLength(500)] public string GoodsDescription { get; set; } = "";
    [Required, MaxLength(100)] public string CountryOfOrigin { get; set; } = "";
    [Precision(18, 4)] public decimal Quantity { get; set; }
    public int PackageCount { get; set; }
    [Required, MaxLength(30)] public string Unit { get; set; } = "";
    [Precision(18, 3)] public decimal NetWeightKg { get; set; }
    [Precision(18, 3)] public decimal GrossWeightKg { get; set; }
    [Precision(18, 2)] public decimal DeclaredValue { get; set; }
    [Required, MaxLength(3)] public string CurrencyCode { get; set; } = "";
    [MaxLength(1000)] public string Notes { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ForeignCustomsDeclaration? Declaration { get; set; }
}
