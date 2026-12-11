using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProductionCapacityPlannerTests
{
    [Fact]
    public void AllocatesOperationsAcrossCalendarDaysWithinCapacity()
    {
        var demands = new[] { new CapacityDemand(1, 100, 4m, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc), 1) };
        var routings = new[] { new CapacityRouting(1, 100, 10, 1, 30m, 20m) };
        var calendar = new[]
        {
            new CapacityCalendarDay(10, new DateOnly(2026, 12, 11), 50m),
            new CapacityCalendarDay(10, new DateOnly(2026, 12, 12), 60m)
        };

        var result = ProductionCapacityPlanner.Calculate(demands, routings, calendar,
            new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 12));

        Assert.Equal(2, result.Allocations.Count);
        Assert.Equal(50m, result.Allocations[0].RequiredMinutes);
        Assert.Equal(60m, result.Allocations[1].RequiredMinutes);
        Assert.Empty(result.Unscheduled);
    }

    [Fact]
    public void ReportsCapacityShortageAndMissingRoutingSeparately()
    {
        var demands = new[]
        {
            new CapacityDemand(1, 100, 10m, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc), 1),
            new CapacityDemand(2, 200, 1m, new DateTime(2026, 12, 20, 0, 0, 0, DateTimeKind.Utc), 2)
        };
        var routings = new[] { new CapacityRouting(1, 100, 10, 1, 0m, 10m) };
        var calendar = new[] { new CapacityCalendarDay(10, new DateOnly(2026, 12, 11), 30m) };

        var result = ProductionCapacityPlanner.Calculate(demands, routings, calendar,
            new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 11));

        Assert.Equal(2, result.Unscheduled.Count);
        Assert.Contains(result.Unscheduled, x => x.UnscheduledMinutes == 70m);
        Assert.Contains(result.Unscheduled, x => x.RoutingId == 0);
    }

    [Fact]
    public void RejectsInvalidStandardTimes()
    {
        var routings = new[] { new CapacityRouting(1, 100, 10, 1, 0m, 0m) };
        Assert.Throws<InvalidOperationException>(() => ProductionCapacityPlanner.Calculate(
            new[] { new CapacityDemand(1, 100, 1m, DateTime.UtcNow, 1) }, routings,
            Array.Empty<CapacityCalendarDay>(), new DateOnly(2026, 12, 11), new DateOnly(2026, 12, 12)));
    }
}
