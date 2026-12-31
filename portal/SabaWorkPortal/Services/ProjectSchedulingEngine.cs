using System;
using System.Collections.Generic;
using System.Linq;

namespace SabaWorkPortal.Services;

public enum ProjectDependencyType
{
    FinishToStart,
    StartToStart,
    FinishToFinish,
    StartToFinish
}

public sealed record ProjectScheduleActivity(
    int Id,
    string Title,
    DateOnly EarliestStart,
    int DurationWorkingDays);

public sealed record ProjectScheduleDependency(
    int PredecessorId,
    int SuccessorId,
    ProjectDependencyType Type,
    int LagWorkingDays = 0);

public sealed record ScheduledActivity(
    int Id,
    string Title,
    DateOnly EarlyStart,
    DateOnly EarlyFinish,
    DateOnly LateStart,
    DateOnly LateFinish,
    int TotalFloatWorkingDays,
    bool IsCritical);

public sealed record ProjectScheduleResult(
    DateOnly ProjectStart,
    DateOnly ProjectFinish,
    IReadOnlyList<ScheduledActivity> Activities,
    IReadOnlyList<int> CriticalPathActivityIds);

/// <summary>
/// CPM scheduler with all four precedence relationships. Durations and lags are
/// expressed in working days; weekends and company holidays are excluded.
/// Negative lag (lead) is supported.
/// </summary>
public sealed class ProjectSchedulingEngine
{
    public ProjectScheduleResult Calculate(
        IReadOnlyCollection<ProjectScheduleActivity> activities,
        IReadOnlyCollection<ProjectScheduleDependency> dependencies,
        ProjectWorkingCalendar calendar)
    {
        ArgumentNullException.ThrowIfNull(activities);
        ArgumentNullException.ThrowIfNull(dependencies);
        ArgumentNullException.ThrowIfNull(calendar);
        if (activities.Count == 0) throw new ArgumentException("At least one activity is required.", nameof(activities));

        var byId = new Dictionary<int, ProjectScheduleActivity>();
        foreach (var activity in activities)
        {
            if (activity.Id <= 0) throw new ArgumentException("Activity IDs must be positive.");
            if (activity.DurationWorkingDays <= 0) throw new ArgumentException($"Activity {activity.Id} must have a positive working-day duration.");
            if (!byId.TryAdd(activity.Id, activity)) throw new ArgumentException($"Duplicate activity ID {activity.Id}.");
        }

        var incoming = byId.Keys.ToDictionary(id => id, _ => new List<ProjectScheduleDependency>());
        var outgoing = byId.Keys.ToDictionary(id => id, _ => new List<ProjectScheduleDependency>());
        foreach (var dependency in dependencies)
        {
            if (!byId.ContainsKey(dependency.PredecessorId) || !byId.ContainsKey(dependency.SuccessorId))
                throw new ArgumentException("A dependency references an activity outside this project.");
            if (dependency.PredecessorId == dependency.SuccessorId)
                throw new ArgumentException("An activity cannot depend on itself.");
            incoming[dependency.SuccessorId].Add(dependency);
            outgoing[dependency.PredecessorId].Add(dependency);
        }

        var topological = TopologicalOrder(byId.Keys, incoming, outgoing);
        var earlyStart = new Dictionary<int, DateOnly>();
        var earlyFinish = new Dictionary<int, DateOnly>();

        foreach (var id in topological)
        {
            var activity = byId[id];
            var start = calendar.NormalizeForward(activity.EarliestStart);
            foreach (var link in incoming[id])
            {
                var predecessor = byId[link.PredecessorId];
                var predecessorStart = earlyStart[predecessor.Id];
                var predecessorFinish = earlyFinish[predecessor.Id];
                var required = RequiredSuccessorStart(link, predecessor, activity, predecessorStart, predecessorFinish, calendar);
                if (required > start) start = required;
            }
            earlyStart[id] = start;
            earlyFinish[id] = calendar.AddWorkingDays(start, activity.DurationWorkingDays - 1);
        }

        var projectStart = earlyStart.Values.Min();
        var projectFinish = earlyFinish.Values.Max();
        var lateStart = new Dictionary<int, DateOnly>();
        var lateFinish = new Dictionary<int, DateOnly>();

        foreach (var id in topological.AsEnumerable().Reverse())
        {
            var activity = byId[id];
            var latest = calendar.AddWorkingDays(projectFinish, -(activity.DurationWorkingDays - 1));
            foreach (var link in outgoing[id])
            {
                var successor = byId[link.SuccessorId];
                var candidate = LatestPredecessorStart(link, activity, successor, lateStart[successor.Id], calendar);
                if (candidate < latest) latest = candidate;
            }
            lateStart[id] = latest;
            lateFinish[id] = calendar.AddWorkingDays(latest, activity.DurationWorkingDays - 1);
        }

        var scheduled = activities
            .Select(activity =>
            {
                var totalFloat = calendar.WorkingDayDistance(earlyStart[activity.Id], lateStart[activity.Id]);
                if (totalFloat < 0) throw new InvalidOperationException("The schedule contains an infeasible constraint set.");
                return new ScheduledActivity(
                    activity.Id,
                    activity.Title,
                    earlyStart[activity.Id],
                    earlyFinish[activity.Id],
                    lateStart[activity.Id],
                    lateFinish[activity.Id],
                    totalFloat,
                    totalFloat == 0);
            })
            .OrderBy(x => x.EarlyStart)
            .ThenBy(x => x.Id)
            .ToArray();

        return new ProjectScheduleResult(
            projectStart,
            projectFinish,
            scheduled,
            scheduled.Where(x => x.IsCritical).Select(x => x.Id).ToArray());
    }

    private static DateOnly RequiredSuccessorStart(
        ProjectScheduleDependency link,
        ProjectScheduleActivity predecessor,
        ProjectScheduleActivity successor,
        DateOnly predecessorStart,
        DateOnly predecessorFinish,
        ProjectWorkingCalendar calendar)
    {
        return link.Type switch
        {
            ProjectDependencyType.FinishToStart =>
                calendar.AddWorkingDays(predecessorFinish, link.LagWorkingDays + 1),
            ProjectDependencyType.StartToStart =>
                calendar.AddWorkingDays(predecessorStart, link.LagWorkingDays),
            ProjectDependencyType.FinishToFinish =>
                calendar.AddWorkingDays(predecessorFinish, link.LagWorkingDays - successor.DurationWorkingDays + 1),
            ProjectDependencyType.StartToFinish =>
                calendar.AddWorkingDays(predecessorStart, link.LagWorkingDays - successor.DurationWorkingDays + 1),
            _ => throw new ArgumentOutOfRangeException(nameof(link.Type))
        };
    }

    private static DateOnly LatestPredecessorStart(
        ProjectScheduleDependency link,
        ProjectScheduleActivity predecessor,
        ProjectScheduleActivity successor,
        DateOnly successorLateStart,
        ProjectWorkingCalendar calendar)
    {
        return link.Type switch
        {
            ProjectDependencyType.FinishToStart =>
                calendar.AddWorkingDays(successorLateStart, -(predecessor.DurationWorkingDays + link.LagWorkingDays)),
            ProjectDependencyType.StartToStart =>
                calendar.AddWorkingDays(successorLateStart, -link.LagWorkingDays),
            ProjectDependencyType.FinishToFinish =>
                calendar.AddWorkingDays(successorLateStart,
                    successor.DurationWorkingDays - predecessor.DurationWorkingDays - link.LagWorkingDays),
            ProjectDependencyType.StartToFinish =>
                calendar.AddWorkingDays(successorLateStart,
                    successor.DurationWorkingDays - 1 - link.LagWorkingDays),
            _ => throw new ArgumentOutOfRangeException(nameof(link.Type))
        };
    }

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
        if (order.Count != degree.Count) throw new ArgumentException("Dependency cycle detected. The project network must be acyclic.");
        return order;
    }
}

public sealed class ProjectWorkingCalendar
{
    private readonly HashSet<DayOfWeek> _nonWorkingDays;
    private readonly HashSet<DateOnly> _holidays;
    private readonly HashSet<DateOnly> _workingDayOverrides;

    public ProjectWorkingCalendar(
        IEnumerable<DayOfWeek>? nonWorkingDays = null,
        IEnumerable<DateOnly>? holidays = null,
        IEnumerable<DateOnly>? workingDayOverrides = null)
    {
        _nonWorkingDays = (nonWorkingDays ?? [DayOfWeek.Friday]).ToHashSet();
        _holidays = (holidays ?? []).ToHashSet();
        _workingDayOverrides = (workingDayOverrides ?? []).ToHashSet();
        if (_nonWorkingDays.Count == 7) throw new ArgumentException("A work calendar must contain at least one working weekday.", nameof(nonWorkingDays));
    }

    public bool IsWorkingDay(DateOnly date) =>
        _workingDayOverrides.Contains(date) || (!_nonWorkingDays.Contains(date.DayOfWeek) && !_holidays.Contains(date));

    public DateOnly NormalizeForward(DateOnly date)
    {
        while (!IsWorkingDay(date)) date = date.AddDays(1);
        return date;
    }

    public DateOnly NormalizeBackward(DateOnly date)
    {
        while (!IsWorkingDay(date)) date = date.AddDays(-1);
        return date;
    }

    public DateOnly AddWorkingDays(DateOnly date, int workingDays)
    {
        var wasNonWorking = !IsWorkingDay(date);
        date = workingDays < 0 ? NormalizeBackward(date) : NormalizeForward(date);
        var remaining = Math.Max(0L, Math.Abs((long)workingDays) - (workingDays < 0 && wasNonWorking ? 1 : 0));
        var direction = workingDays < 0 ? -1 : 1;
        long attempts = 0;
        var maxAttempts = checked(remaining * 7 + _holidays.Count + _nonWorkingDays.Count + 14L);
        while (remaining > 0)
        {
            if (++attempts > maxAttempts) throw new InvalidOperationException("The work calendar has no reachable working date.");
            date = date.AddDays(direction);
            if (IsWorkingDay(date)) remaining--;
        }
        return date;
    }

    public int WorkingDayDistance(DateOnly from, DateOnly to)
    {
        from = NormalizeForward(from);
        to = NormalizeForward(to);
        if (from == to) return 0;
        var direction = to > from ? 1 : -1;
        var count = 0;
        var cursor = from;
        while (cursor != to)
        {
            cursor = cursor.AddDays(direction);
            if (IsWorkingDay(cursor)) count += direction;
        }
        return count;
    }
}
