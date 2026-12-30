using System.ComponentModel.DataAnnotations;

namespace SabaWorkPortal.Models;

public sealed class InventoryCategory
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(160)] public string Name { get; set; } = "";
    public int? ParentId { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class InventoryUnit
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(24)] public string Code { get; set; } = "";
    [Required, MaxLength(80)] public string Name { get; set; } = "";
    [MaxLength(12)] public string? Symbol { get; set; }
    public bool IsBaseUnit { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class InventoryUnitConversion
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int FromUnitId { get; set; }
    public int ToUnitId { get; set; }
    public decimal Factor { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class InventoryBin
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int WarehouseLocationId { get; set; }
    public int? ParentBinId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(100)] public string Name { get; set; } = "";
    [Required, MaxLength(20)] public string LevelType { get; set; } = "Shelf";
    public decimal? Capacity { get; set; }
    public bool IsActive { get; set; } = true;
}
