using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ManufacturingBomEffectiveSelectorTests
{
    [Fact]
    public void SelectsLatestApprovedBomEffectiveAtPlanningStart()
    {
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var boms = new[]
        {
            new ManufacturingBom { Id = 1, ProductItemId = 10, Status = ManufacturingBomStatus.Approved, ApprovedAtUtc = start.AddDays(-20), EffectiveFromUtc = start.AddDays(-20), Version = "1" },
            new ManufacturingBom { Id = 2, ProductItemId = 10, Status = ManufacturingBomStatus.Approved, ApprovedAtUtc = start.AddDays(-5), EffectiveFromUtc = start.AddDays(-5), Version = "2" },
            new ManufacturingBom { Id = 3, ProductItemId = 10, Status = ManufacturingBomStatus.Approved, ApprovedAtUtc = start, EffectiveFromUtc = start.AddDays(10), Version = "3-future" },
            new ManufacturingBom { Id = 4, ProductItemId = 10, Status = ManufacturingBomStatus.Draft, EffectiveFromUtc = start.AddDays(-1), Version = "draft" },
            new ManufacturingBom { Id = 5, ProductItemId = 20, Status = ManufacturingBomStatus.Approved, ApprovedAtUtc = start, EffectiveFromUtc = start.AddDays(1), Version = "not-yet-effective" }
        };

        var selected = ManufacturingBomEffectiveSelector.SelectForDate(boms, start);

        var bom = Assert.Single(selected);
        Assert.Equal(10, bom.ProductItemId);
        Assert.Equal(2, bom.Id);
        Assert.Equal("2", bom.Version);
    }

    [Fact]
    public void UsesHighestIdWhenApprovedRevisionsShareEffectiveTimestamp()
    {
        var effective = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var boms = new[]
        {
            new ManufacturingBom { Id = 7, ProductItemId = 30, Status = ManufacturingBomStatus.Approved, ApprovedAtUtc = effective, EffectiveFromUtc = effective },
            new ManufacturingBom { Id = 8, ProductItemId = 30, Status = ManufacturingBomStatus.Approved, ApprovedAtUtc = effective, EffectiveFromUtc = effective }
        };

        var selected = ManufacturingBomEffectiveSelector.SelectForDate(boms, effective);

        Assert.Equal(8, Assert.Single(selected).Id);
    }
}
