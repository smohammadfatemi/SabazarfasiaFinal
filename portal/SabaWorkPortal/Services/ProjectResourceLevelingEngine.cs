using System;
using System.Collections.Generic;
using System.Linq;

namespace SabaWorkPortal.Services;

public sealed record ProjectTaskResourceDemand(int TaskId, int ResourceId, int UnitsPercent);

public sealed record ResourceLeveledActivity(
    ScheduledActivity Schedule,
    int ResourceDelayWorkingDays);

public sealed record ProjectResourceLevelingResult(
    DateOnly ProjectStart,
    DateOnly ProjectFinish,
    IReadOnlyList<ResourceLeveledActivity> Activities,
    IReadOnlyList<int> CriticalPathActivityIds);

/// <summary>
/// Forward resource leveling. Activities are placed in dependency order and
/// delayed to the first working-day window where every assigned resource has
/// enough remaining capacity for the full activity duration.
/// </summary>
public sealed class ProjectResourceLevelingEngine
{
    public ProjectResourceLevelingResult Level(
        IReadOnlyCollection<ProjectScheduleActivity> activities,
        IReadOnlyCollection<ProjectScheduleDependency> dependencies,
        IReadOnlyDictionary<int, int> resourceCapacities,
        IReadOnlyCollection<ProjectTaskResourceDemand> demands,
        ProjectWorkingCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(resourceCapacities);
        ArgumentNullException.ThrowIfNull(demands);
        ArgumentNullException.ThrowIfNull(calendar);

        var baseSchedule = new ProjectSchedulingEngine().Calculate(activities, dependencies, calendar);
        var baseById = baseSchedule.Activities.ToDictionary(x => x.Id);
        var activityById = activities.ToDictionary(x => x.Id);
        var incoming = activityById.Keys.ToDictionary(id => id, _ => new List<ProjectScheduleDependency>());
        var outgoing = activityById.Keys.ToDictionary(id => id, _ => new List<ProjectScheduleDependency>());
        foreach (var link in dependencies)
        {
            incoming[link.SuccessorId].Add(link);
            outgoing[link.PredecessorId].Add(link);
        }

        foreach (var capacity in resourceCapacities)
            if (capacity.Value is < 1 or > 10000)
                throw new ArgumentException($"Resource {capacity.Key} has an invalid capacity.");

        var demandsByTask = demands.GroupBy(x => x.TaskId).ToDictionary(x => x.Key, x => x.ToArray());
        foreach (var demand in demands)
        {
            if (!activityById.ContainsKey(demand.TaskId))
                throw new ArgumentException($"Resource demand references missing task {demand.TaskId}.");
            if (!resourceCapacities.TryGetValue(demand.ResourceId, out var capacity))
                throw new ArgumentException($"Resource {demand.ResourceId} has no capacity definition.");
            if (demand.UnitsPercent is < 1 or > 10000 || demand.UnitsPercent > capacity)
                throw new ArgumentException($"Task {demand.TaskId} exceeds resource {demand.ResourceId} capacity.");
        }

        var order = TopologicalOrder(activityById.Keys, incoming, outgoing);
        var starts = new Dictionary<int, DateOnly>();
        var finishes = new Dictionary<int, DateOnly>();
        var dailyLoad = new Dictionary<(int ResourceId, DateOnly Date), int>();

        foreach (var id in order)
        {
            var activity = activityById[id];
            var start = baseById[id].EarlyStart;
            foreach (var link in incoming[id])
            {
                var predecessor = activityById[link.PredecessorId];
                var required = RequiredSuccessorStart(
                    link, predecessor, activity, starts[predecessor.Id], finishes[predecessor.Id], calendar);
                if (required > start) start = required;
            }

            var taskDemands = demandsByTask.GetValueOrDefault(id) ?? [];
            var attempts = 0;
            while (taskDemands.Length > 0 && !HasCapacity(start, activity.DurationWorkingDays, taskDemands, resourceCapacities, dailyLoad, calendar))
            {
                if (++attempts > 36500) throw new InvalidOperationException($"Resource leveling could not find capacity for task {id} within 100 years.");
                start = calendar.AddWorkingDays(start, 1);
            }

            starts[id] = start;
            finishes[id] = calendar.AddWorkingDays(start, activity.DurationWorkingDays - 1);
            Reserve(start, activity.DurationWorkingDays, taskDemands, dailyLoad, calendar);
        }

        var leveledInputs = activities
            .Select(x => x with { EarliestStart = starts[x.Id] })
            .ToArray();
        var leveled = new ProjectSchedulingEngine().Calculate(leveledInputs, dependencies, calendar);
        var results = leveled.Activities.Select(s => new ResourceLeveledActivity(
            s,
            calendar.WorkingDayDistance(baseById[s.Id].EarlyStart, s.EarlyStart))).ToArray();

        return new ProjectResourceLevelingResult(
            leveled.ProjectStart,
            leveled.ProjectFinish,
            results,
            leveled.CriticalPathActivityIds);
    }

    private static bool HasCapacity(
        DateOnly start,
        int duration,
        IReadOnlyList<ProjectTaskResourceDemand> demands,
        IReadOnlyDictionary<int, int> capacities,
        IReadOnlyDictionary<(int ResourceId, DateOnly Date), int> load,
        ProjectWorkingCalendar calendar)
    {
        for (var day = 0; day < duration; day++)
        {
            var date = calendar.AddWorkingDays(start, day);
            foreach (var demand in demands)
            {
                var used = load.GetValueOrDefault((demand.ResourceId, date));
                if (used + demand.UnitsPercent > capacities[demand.ResourceId]) return false;
            }
        }
        return true;
    }

    private static void Reserve(
        DateOnly start,
        int duration,
        IReadOnlyList<ProjectTaskResourceDemand> demands,
        IDictionary<(int ResourceId, DateOnly Date), int> load,
        ProjectWorkingCalendar calendar)
    {
        for (var day = 0; day < duration; day++)
        {
            var date = calendar.AddWorkingDays(start, day);
            foreach (var demand in demands)
            {
                var key = (demand.ResourceId, date);
                var current = load.TryGetValue(key, out var used) ? used : 0;
                load[key] = current + demand.UnitsPercent;
            }
        }
    }

    private static DateOnly RequiredSuccessorStart(
        ProjectScheduleDependency link,
        ProjectScheduleActivity predecessor,
        ProjectScheduleActivity successor,
        DateOnly predecessorStart,
        DateOnly predecessorFinish,
        ProjectWorkingCalendar calendar) =>
        link.Type switch
        {
            ProjectDependencyType.FinishToStart => calendar.AddWorkingDays(predecessorFinish, link.LagWorkingDays + 1),
            ProjectDependencyType.StartToStart => calendar.AddWorkingDays(predecessorStart, link.LagWorkingDays),
            ProjectDependencyType.FinishToFinish => calendar.AddWorkingDays(predecessorFinish, link.LagWorkingDays - successor.DurationWorkingDays + 1),
            ProjectDependencyType.StartToFinish => calendar.AddWorkingDays(predecessorStart, link.LagWorkingDays - successor.DurationWorkingDays + 1),
            _ => throw new ArgumentOutOfRangeException(nameof(link.Type))
        };

    private static IReadOnlyList<int> TopologicalOrder(
        IEnumerable<int> ids,
        IReadOnlyDictionary<int, List<ProjectScheduleDependency>> incoming,
        IReadOnlyDictionary<int, List<ProjectScheduleDependency>> outgoing)
    {
        var degree = ids.ToDictionary(id => id, id => incoming[id].Count);
        var ready = new Queue<int>(degree.Where(x => x.Value == 0).Select(x => x.Key).OrderBy(x => x));
        var order = new List<int>(degree.Count);
        while (ready.TryDequeue(out var id))
        {
            order.Add(id);
            foreach (var edge in outgoing[id])
            {
                degree[edge.SuccessorId]--;
                if (degree[edge.SuccessorId] == 0) ready.Enqueue(edge.SuccessorId);
            }
        }
        if (order.Count != degree.Count) throw new ArgumentException("Dependency cycle detected.");
        return order;
    }
}
