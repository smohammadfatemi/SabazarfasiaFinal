using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProductionRoutingEffectiveSelectorTests
{
    [Fact]
    public void ExcludesRoutesIntroducedAfterPlanningHorizonStarts()
    {
        var start = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        var operations = new[]
        {
            new ProductionRoutingOperation { Id = 1, ProductItemId = 10, Sequence = 1, IsActive = true, EffectiveFromUtc = start.AddDays(-20), EffectiveToUtc = start.AddDays(5) },
            new ProductionRoutingOperation { Id = 2, ProductItemId = 10, Sequence = 1, IsActive = true, EffectiveFromUtc = start.AddDays(10) },
            new ProductionRoutingOperation { Id = 3, ProductItemId = 10, Sequence = 2, IsActive = true, EffectiveFromUtc = start.AddDays(-5) },
            new ProductionRoutingOperation { Id = 4, ProductItemId = 10, Sequence = 3, IsActive = false, EffectiveFromUtc = start.AddDays(-5) },
            new ProductionRoutingOperation { Id = 5, ProductItemId = 20, Sequence = 1, IsActive = true, EffectiveFromUtc = start.AddDays(-5), EffectiveToUtc = start.AddDays(-1) }
        };

        var selected = ProductionRoutingEffectiveSelector.SelectForDate(operations, start);

        Assert.Equal(new long[] { 1, 3 }, selected.Select(x => x.Id));
    }
}
