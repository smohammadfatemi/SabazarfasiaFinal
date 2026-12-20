using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public enum UmiMomEngineeringItemType
{
    RawMaterial = 1,
    SemiFinished = 2,
    FinishedProduct = 3,
    Packaging = 4,
    ExternalComponent = 5,
    Tooling = 6
}

public enum UmiMomEngineeringBomStatus
{
    Draft = 1,
    Approved = 2
}

/// <summary>Project-scoped master item for an independent UMI-MOM engineering workspace.</summary>
public sealed class UmiMomEngineeringItem
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public UmiMomEngineeringItemType ItemType { get; set; }
    public string UnitCode { get; set; } = "";
    public string Specification { get; set; } = "";
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UmiMomEngineeringBom
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Guid ProductItemId { get; set; }
    public string Version { get; set; } = "";
    public decimal OutputQuantity { get; set; } = 1m;
    public DateOnly EffectiveFrom { get; set; }
    public UmiMomEngineeringBomStatus Status { get; set; } = UmiMomEngineeringBomStatus.Draft;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ApprovedAtUtc { get; set; }
}

public sealed class UmiMomEngineeringBomLine
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid BomId { get; set; }
    public Guid ComponentItemId { get; set; }
    public decimal QuantityPerOutput { get; set; }
    public decimal ScrapAllowancePercent { get; set; }
    public int Sequence { get; set; }
}


public sealed class UmiMomWorkCenter
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public string Code { get; set; } = "";
    public string Name { get; set; } = "";
    public int AvailableMinutesPerShift { get; set; } = 480;
    public int ShiftsPerDay { get; set; } = 1;
    public decimal EfficiencyPercent { get; set; } = 85m;
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UmiMomRoutingOperation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Guid ProductItemId { get; set; }
    public Guid WorkCenterId { get; set; }
    public int Sequence { get; set; }
    public string OperationCode { get; set; } = "";
    public string OperationName { get; set; } = "";
    public decimal SetupMinutes { get; set; }
    public decimal RunMinutesPerUnit { get; set; }
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UmiMomWorkCenterConfiguration : IEntityTypeConfiguration<UmiMomWorkCenter>
{
    public void Configure(EntityTypeBuilder<UmiMomWorkCenter> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.Code }).IsUnique();
        b.Property(x => x.Code).HasMaxLength(80).IsRequired();
        b.Property(x => x.Name).HasMaxLength(180).IsRequired();
        b.Property(x => x.EfficiencyPercent).HasPrecision(9, 6);
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_UmiMomWorkCenter_AvailableMinutes", "[AvailableMinutesPerShift] >= 1 AND [AvailableMinutesPerShift] <= 1440");
            t.HasCheckConstraint("CK_UmiMomWorkCenter_Shifts", "[ShiftsPerDay] >= 1 AND [ShiftsPerDay] <= 4");
            t.HasCheckConstraint("CK_UmiMomWorkCenter_Efficiency", "CAST([EfficiencyPercent] AS NUMERIC) >= 1 AND CAST([EfficiencyPercent] AS NUMERIC) <= 100");
        });
    }
}

public sealed class UmiMomRoutingOperationConfiguration : IEntityTypeConfiguration<UmiMomRoutingOperation>
{
    public void Configure(EntityTypeBuilder<UmiMomRoutingOperation> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.ProductItemId, x.Sequence, x.EffectiveFrom }).IsUnique();
        b.HasIndex(x => new { x.ProjectId, x.ProductItemId, x.EffectiveFrom, x.IsActive });
        b.Property(x => x.OperationCode).HasMaxLength(80).IsRequired();
        b.Property(x => x.OperationName).HasMaxLength(180).IsRequired();
        b.Property(x => x.SetupMinutes).HasPrecision(20, 6);
        b.Property(x => x.RunMinutesPerUnit).HasPrecision(20, 6);
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UmiMomEngineeringItem>().WithMany().HasForeignKey(x => x.ProductItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UmiMomWorkCenter>().WithMany().HasForeignKey(x => x.WorkCenterId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_UmiMomRoutingOperation_Sequence", "[Sequence] >= 1");
            t.HasCheckConstraint("CK_UmiMomRoutingOperation_Setup", "CAST([SetupMinutes] AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_UmiMomRoutingOperation_Run", "CAST([RunMinutesPerUnit] AS NUMERIC) > 0");
            t.HasCheckConstraint("CK_UmiMomRoutingOperation_EffectiveRange", "[EffectiveTo] IS NULL OR [EffectiveTo] >= [EffectiveFrom]");
        });
    }
}

public sealed class UmiMomEngineeringItemConfiguration : IEntityTypeConfiguration<UmiMomEngineeringItem>
{
    public void Configure(EntityTypeBuilder<UmiMomEngineeringItem> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.Code }).IsUnique();
        b.Property(x => x.Code).HasMaxLength(80).IsRequired();
        b.Property(x => x.Name).HasMaxLength(180).IsRequired();
        b.Property(x => x.UnitCode).HasMaxLength(24).IsRequired();
        b.Property(x => x.Specification).HasMaxLength(1000).IsRequired();
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t => t.HasCheckConstraint("CK_UmiMomEngineeringItem_Code", "length(trim(Code)) > 0"));
    }
}

public sealed class UmiMomEngineeringBomConfiguration : IEntityTypeConfiguration<UmiMomEngineeringBom>
{
    public void Configure(EntityTypeBuilder<UmiMomEngineeringBom> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.ProductItemId, x.Version }).IsUnique();
        b.HasIndex(x => new { x.ProjectId, x.ProductItemId, x.EffectiveFrom, x.Status });
        b.Property(x => x.Version).HasMaxLength(40).IsRequired();
        b.Property(x => x.OutputQuantity).HasPrecision(20, 6);
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UmiMomEngineeringItem>().WithMany().HasForeignKey(x => x.ProductItemId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("CK_UmiMomEngineeringBom_OutputQuantity", "CAST([OutputQuantity] AS NUMERIC) > 0"));
    }
}

public sealed class UmiMomEngineeringBomLineConfiguration : IEntityTypeConfiguration<UmiMomEngineeringBomLine>
{
    public void Configure(EntityTypeBuilder<UmiMomEngineeringBomLine> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.BomId, x.Sequence }).IsUnique();
        b.HasIndex(x => new { x.BomId, x.ComponentItemId }).IsUnique();
        b.Property(x => x.QuantityPerOutput).HasPrecision(20, 6);
        b.Property(x => x.ScrapAllowancePercent).HasPrecision(9, 6);
        b.HasOne<UmiMomEngineeringBom>().WithMany().HasForeignKey(x => x.BomId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UmiMomEngineeringItem>().WithMany().HasForeignKey(x => x.ComponentItemId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => {
            t.HasCheckConstraint("CK_UmiMomEngineeringBomLine_Quantity", "CAST([QuantityPerOutput] AS NUMERIC) > 0");
            t.HasCheckConstraint("CK_UmiMomEngineeringBomLine_Scrap", "CAST([ScrapAllowancePercent] AS NUMERIC) >= 0 AND CAST([ScrapAllowancePercent] AS NUMERIC) <= 100");
            t.HasCheckConstraint("CK_UmiMomEngineeringBomLine_Sequence", "[Sequence] >= 1");
        });
    }
}
