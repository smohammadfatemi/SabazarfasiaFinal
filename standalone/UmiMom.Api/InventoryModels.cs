using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

public enum UmiMomInventoryQualityStatus
{
    Quarantine = 1,
    Released = 2,
    Rejected = 3
}

public enum UmiMomInventoryMovementType
{
    Receipt = 1,
    QualityStatusChange = 2,
    Issue = 3,
    Reservation = 4,
    ReservationRelease = 5,
    Adjustment = 6
}

public sealed class UmiMomInventoryLot
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Guid ItemId { get; set; }
    public string LotCode { get; set; } = "";
    public string WarehouseCode { get; set; } = "";
    public decimal OnHandQuantity { get; set; }
    public decimal ReservedQuantity { get; set; }
    public decimal UnitCost { get; set; }
    public DateOnly ReceivedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public UmiMomInventoryQualityStatus QualityStatus { get; set; } = UmiMomInventoryQualityStatus.Quarantine;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}

public sealed class UmiMomInventoryMovement
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ProjectId { get; set; }
    public Guid LotId { get; set; }
    public UmiMomInventoryMovementType MovementType { get; set; }
    public decimal? Quantity { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string ReferenceCode { get; set; } = "";
    public string Notes { get; set; } = "";
}


public sealed class UmiMomMaterialReservation
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid ReservationBatchId { get; set; }
    public Guid ProjectId { get; set; }
    public Guid ProductItemId { get; set; }
    public Guid ItemId { get; set; }
    public Guid LotId { get; set; }
    public string ReferenceCode { get; set; } = "";
    public decimal Quantity { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public DateTime? ReleasedAtUtc { get; set; }
}

public sealed class UmiMomMaterialReservationConfiguration : IEntityTypeConfiguration<UmiMomMaterialReservation>
{
    public void Configure(EntityTypeBuilder<UmiMomMaterialReservation> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.ReservationBatchId, x.IsActive });
        b.HasIndex(x => new { x.ProjectId, x.ItemId, x.IsActive });
        b.Property(x => x.ReferenceCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.Quantity).HasPrecision(20, 6);
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UmiMomEngineeringItem>().WithMany().HasForeignKey(x => x.ProductItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UmiMomEngineeringItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<UmiMomInventoryLot>().WithMany().HasForeignKey(x => x.LotId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("CK_UmiMomMaterialReservation_Quantity", "CAST([Quantity] AS NUMERIC) > 0"));
    }
}

public sealed class UmiMomInventoryLotConfiguration : IEntityTypeConfiguration<UmiMomInventoryLot>
{
    public void Configure(EntityTypeBuilder<UmiMomInventoryLot> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.LotCode }).IsUnique();
        b.HasIndex(x => new { x.ProjectId, x.ItemId, x.QualityStatus, x.ExpiresOn, x.ReceivedOn });
        b.Property(x => x.LotCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.WarehouseCode).HasMaxLength(80).IsRequired();
        b.Property(x => x.OnHandQuantity).HasPrecision(20, 6);
        b.Property(x => x.ReservedQuantity).HasPrecision(20, 6);
        b.Property(x => x.UnitCost).HasPrecision(20, 6);
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UmiMomEngineeringItem>().WithMany().HasForeignKey(x => x.ItemId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_UmiMomInventoryLot_OnHand", "CAST([OnHandQuantity] AS NUMERIC) >= 0");
            t.HasCheckConstraint("CK_UmiMomInventoryLot_Reserved", "CAST([ReservedQuantity] AS NUMERIC) >= 0 AND CAST([ReservedQuantity] AS NUMERIC) <= CAST([OnHandQuantity] AS NUMERIC)");
            t.HasCheckConstraint("CK_UmiMomInventoryLot_UnitCost", "CAST([UnitCost] AS NUMERIC) >= 0");
        });
    }
}

public sealed class UmiMomInventoryMovementConfiguration : IEntityTypeConfiguration<UmiMomInventoryMovement>
{
    public void Configure(EntityTypeBuilder<UmiMomInventoryMovement> b)
    {
        b.HasKey(x => x.Id);
        b.HasIndex(x => new { x.ProjectId, x.LotId, x.OccurredAtUtc });
        b.Property(x => x.Quantity).HasPrecision(20, 6);
        b.Property(x => x.ReferenceCode).HasMaxLength(100).IsRequired();
        b.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        b.HasOne<InvestmentProject>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Cascade);
        b.HasOne<UmiMomInventoryLot>().WithMany().HasForeignKey(x => x.LotId).OnDelete(DeleteBehavior.Cascade);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("CK_UmiMomInventoryMovement_Quantity", "[Quantity] IS NULL OR CAST([Quantity] AS NUMERIC) > 0");
        });
    }
}
