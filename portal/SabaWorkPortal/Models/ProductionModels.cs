using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public enum ProductionBomStatus { Draft = 1, Approved = 2, Retired = 3 }
public enum ProductionOrderStatus { Planned = 1, Released = 2, InProgress = 3, Completed = 4, Cancelled = 5 }

/// <summary>Versioned bill of materials. Approved revisions are immutable once referenced by an order.</summary>
public sealed class ProductionBom
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [MaxLength(64)] public string Code { get; set; } = "";
    [MaxLength(200)] public string Name { get; set; } = "";
    public int ProductItemId { get; set; }
    public int Revision { get; set; } = 1;
    public ProductionBomStatus Status { get; set; } = ProductionBomStatus.Draft;
    public DateTime EffectiveFromUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public ICollection<ProductionBomLine> Lines { get; set; } = new List<ProductionBomLine>();
}

public sealed class ProductionBomLine
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    public int BomId { get; set; }
    public int MaterialItemId { get; set; }
    public int Sequence { get; set; }
    public decimal QuantityPerUnit { get; set; }
    public decimal ScrapAllowancePercent { get; set; }
    [MaxLength(30)] public string Unit { get; set; } = "";
    [MaxLength(300)] public string? OperationName { get; set; }
}

public sealed class ProductionOrder
{
    public int CompanyId { get; set; }
    public int Id { get; set; }
    [MaxLength(64)] public string OrderNumber { get; set; } = "";
    public int BomId { get; set; }
    public decimal PlannedQuantity { get; set; }
    public decimal GoodQuantity { get; set; }
    public ProductionOrderStatus Status { get; set; } = ProductionOrderStatus.Planned;
    public DateTime? PlannedStartUtc { get; set; }
    public DateTime? PlannedEndUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public byte[] RowVersion { get; set; } = [];
}
