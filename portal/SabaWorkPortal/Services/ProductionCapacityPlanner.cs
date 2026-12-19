namespace SabaWorkPortal.Services;

public sealed record CapacityDemand(long PlanningLineId, int ProductItemId, decimal Quantity, DateTime DueAtUtc, int Priority);
public sealed record CapacityRouting(long RoutingId, int ProductItemId, int WorkCenterId, int Sequence, decimal SetupMinutes, decimal RunMinutesPerUnit);
public sealed record CapacityCalendarDay(int WorkCenterId, DateOnly WorkDate, decimal AvailableMinutes);
public sealed record CapacityAllocation(long PlanningLineId, int ProductItemId, long RoutingId, int WorkCenterId, int Sequence, DateOnly WorkDate, decimal RequiredMinutes, decimal AvailableMinutes);
public sealed record CapacityUnscheduled(long PlanningLineId, int ProductItemId, long RoutingId, int WorkCenterId, int Sequence, decimal UnscheduledMinutes, decimal UnscheduledQuantity, string Reason);
public sealed record CapacityPlanningResult(IReadOnlyList<CapacityAllocation> Allocations, IReadOnlyList<CapacityUnscheduled> Unscheduled, IReadOnlyDictionary<int, decimal> TotalRequiredByWorkCenter, IReadOnlyDictionary<int, decimal> TotalAvailableByWorkCenter);

public static class ProductionCapacityPlanner
{
    public static CapacityPlanningResult Calculate(
        IReadOnlyList<CapacityDemand> demands,
        IReadOnlyList<CapacityRouting> routings,
        IReadOnlyList<CapacityCalendarDay> calendar,
        DateOnly horizonStart,
        DateOnly horizonEnd)
    {
        if (horizonEnd < horizonStart) throw new ArgumentException("Invalid capacity horizon.");
        if (routings.Any(x => x.Sequence < 1 || x.SetupMinutes < 0 || x.RunMinutesPerUnit <= 0))
            throw new InvalidOperationException("Routing sequence and standard times must be valid.");
        if (calendar.Any(x => x.AvailableMinutes < 0))
            throw new InvalidOperationException("Daily available capacity cannot be negative.");

        var capacity = calendar.Where(x => x.WorkDate >= horizonStart && x.WorkDate <= horizonEnd)
            .GroupBy(x => (x.WorkCenterId, x.WorkDate))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.AvailableMinutes));
        var remaining = new Dictionary<(int WorkCenterId, DateOnly WorkDate), decimal>(capacity);
        var allocations = new List<CapacityAllocation>();
        var unscheduled = new List<CapacityUnscheduled>();
        var requiredByCenter = new Dictionary<int, decimal>();
        var availableByCenter = capacity.GroupBy(x => x.Key.WorkCenterId)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Value));

        foreach (var demand in demands.Where(x => x.Quantity > 0)
                     .OrderBy(x => x.DueAtUtc).ThenBy(x => x.Priority).ThenBy(x => x.PlanningLineId))
        {
            var route = routings.Where(x => x.ProductItemId == demand.ProductItemId)
                .OrderBy(x => x.Sequence).ThenBy(x => x.RoutingId).ToList();
            if (route.Count == 0)
            {
                unscheduled.Add(new CapacityUnscheduled(demand.PlanningLineId, demand.ProductItemId, 0, 0, 0,
                    0m, demand.Quantity, "No active manufacturing route is defined for this product."));
                continue;
            }

            var earliestDate = horizonStart;
            foreach (var operation in route)
            {
                var operationMinutes = operation.SetupMinutes + demand.Quantity * operation.RunMinutesPerUnit;
                requiredByCenter[operation.WorkCenterId] = requiredByCenter.GetValueOrDefault(operation.WorkCenterId) + operationMinutes;
                var remainingMinutes = operationMinutes;
                DateOnly? lastAllocatedDate = null;

                for (var date = earliestDate; date <= horizonEnd && remainingMinutes > 0; date = date.AddDays(1))
                {
                    var key = (operation.WorkCenterId, date);
                    if (!remaining.TryGetValue(key, out var available) || available <= 0) continue;
                    var scheduled = Math.Min(remainingMinutes, available);
                    remaining[key] = available - scheduled;
                    allocations.Add(new CapacityAllocation(demand.PlanningLineId, demand.ProductItemId,
                        operation.RoutingId, operation.WorkCenterId, operation.Sequence, date, scheduled, capacity[key]));
                    remainingMinutes -= scheduled;
                    lastAllocatedDate = date;
                }

                if (remainingMinutes > 0)
                {
                    var lastDate = calendar.Where(x => x.WorkCenterId == operation.WorkCenterId &&
                                                        x.WorkDate >= earliestDate && x.WorkDate <= horizonEnd)
                        .Select(x => (DateOnly?)x.WorkDate).Max();
                    unscheduled.Add(new CapacityUnscheduled(demand.PlanningLineId, demand.ProductItemId,
                        operation.RoutingId, operation.WorkCenterId, operation.Sequence, remainingMinutes, 0m,
                        lastDate is null ? "No working capacity is registered for this work center in the horizon." :
                            "The remaining calendar capacity is insufficient for this operation."));
                    break;
                }

                if (lastAllocatedDate.HasValue) earliestDate = lastAllocatedDate.Value;
            }
        }

        return new CapacityPlanningResult(allocations, unscheduled, requiredByCenter, availableByCenter);
    }
}
