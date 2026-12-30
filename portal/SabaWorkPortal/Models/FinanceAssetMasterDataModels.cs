using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace SabaWorkPortal.Models;

public sealed class FinanceAssetGroup
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public int? AssetAccountId { get; set; }
    public int? AssetFinancialAccountId { get; set; }
    public int? CostCenterId { get; set; }
    public int? ProjectId { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceAssetDepreciationTable
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public FinanceDepreciationMethod Method { get; set; } = FinanceDepreciationMethod.StraightLine;
    [Precision(9, 4)] public decimal RatePercent { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceAssetSubGroup
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int AssetGroupId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public int DepreciationTableId { get; set; }
    public int AssetAccountId { get; set; }
    public int AccumulatedDepreciationAccountId { get; set; }
    public int DepreciationExpenseAccountId { get; set; }
    public int? CostCenterId { get; set; }
    public int? ProjectId { get; set; }
    public int? AssetFinancialAccountId { get; set; }
    public int? AccumulatedDepreciationFinancialAccountId { get; set; }
    public int? AccumulatedDepreciationCostCenterId { get; set; }
    public int? AccumulatedDepreciationProjectId { get; set; }
    public int? DepreciationExpenseFinancialAccountId { get; set; }
    public int? DepreciationExpenseCostCenterId { get; set; }
    public int? DepreciationExpenseProjectId { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceAssetLocation
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int? ParentLocationId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    public int Level { get; set; } = 1;
    [MaxLength(8)] public string? C1 { get; set; }
    [MaxLength(8)] public string? C2 { get; set; }
    [MaxLength(8)] public string? C3 { get; set; }
    [MaxLength(8)] public string? C4 { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceAssetPersonnel
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [MaxLength(80)] public string? PersonnelNumber { get; set; }
    [MaxLength(120)] public string? Department { get; set; }
    [MaxLength(40)] public string? PhoneExtension { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceFixedAssetPart
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int AssetId { get; set; }
    [Required, MaxLength(32)] public string Code { get; set; } = "";
    [Required, MaxLength(200)] public string Name { get; set; } = "";
    [Precision(19, 4)] public decimal AcquisitionCost { get; set; }
    [Precision(19, 4)] public decimal AccumulatedDepreciation { get; set; }
    [MaxLength(500)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class FinanceFixedAssetOperation
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int AssetId { get; set; }
    [Required, MaxLength(40)] public string OperationType { get; set; } = "";
    public DateOnly OperationDate { get; set; }
    public int? FromLocationId { get; set; }
    public int? ToLocationId { get; set; }
    public int? FromPersonnelId { get; set; }
    public int? ToPersonnelId { get; set; }
    public int? PreviousConditionCode { get; set; }
    public int? NewConditionCode { get; set; }
    [Precision(19, 4)] public decimal? Amount { get; set; }
    [MaxLength(80)] public string? DocumentNumber { get; set; }
    [Required, MaxLength(1000)] public string Description { get; set; } = "";
    [MaxLength(450)] public string CreatedByUserId { get; set; } = "";
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
public sealed class FinanceAssetLocationCodeLength
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public int Level { get; set; }
    public int Length { get; set; } = 8;
}