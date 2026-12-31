using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProjectSchedulingEngineTests
{
    private static readonly ProjectWorkingCalendar Calendar = new();

    [Theory]
    [InlineData(ProjectDependencyType.FinishToStart, 2, 3)]
    [InlineData(ProjectDependencyType.StartToStart, 0, 1)]
    [InlineData(ProjectDependencyType.FinishToFinish, 0, 1)]
    [InlineData(ProjectDependencyType.StartToFinish, 0, 1)]
    public void SupportsAllFourPrecedenceRelationships(
        ProjectDependencyType type,
        int expectedSuccessorStartOffset,
        int expectedProjectFinishOffset)
    {
        var start = new DateOnly(2027, 1, 2);
        var activities = new[]
        {
            new ProjectScheduleActivity(1, "A", start, 2),
            new ProjectScheduleActivity(2, "B", start, 2)
        };
        var result = new ProjectSchedulingEngine().Calculate(
            activities,
            [new ProjectScheduleDependency(1, 2, type)],
            Calendar);

        var successor = Assert.Single(result.Activities, x => x.Id == 2);
        Assert.Equal(Calendar.AddWorkingDays(start, expectedSuccessorStartOffset), successor.EarlyStart);
        Assert.Equal(Calendar.AddWorkingDays(start, expectedProjectFinishOffset), result.ProjectFinish);
    }

    [Fact]
    public void FinishToStartHonorsCompanyHoliday()
    {
        var start = new DateOnly(2027, 1, 2);
        var calendar = new ProjectWorkingCalendar(
            [DayOfWeek.Friday],
            [new DateOnly(2027, 1, 3)]);
        var result = new ProjectSchedulingEngine().Calculate(
            [
                new ProjectScheduleActivity(1, "A", start, 1),
                new ProjectScheduleActivity(2, "B", start, 1)
            ],
            [new ProjectScheduleDependency(1, 2, ProjectDependencyType.FinishToStart)],
            calendar);

        Assert.Equal(new DateOnly(2027, 1, 4), result.Activities.Single(x => x.Id == 2).EarlyStart);
    }

    [Fact]
    public void IdentifiesCriticalChainAndCalculatesFloatForIndependentWork()
    {
        var start = new DateOnly(2027, 1, 2);
        var result = new ProjectSchedulingEngine().Calculate(
            [
                new ProjectScheduleActivity(1, "A", start, 1),
                new ProjectScheduleActivity(2, "B", start, 1),
                new ProjectScheduleActivity(3, "Independent", start, 1)
            ],
            [new ProjectScheduleDependency(1, 2, ProjectDependencyType.FinishToStart)],
            Calendar);

        Assert.Equal(new[] { 1, 2 }, result.CriticalPathActivityIds);
        Assert.Equal(1, result.Activities.Single(x => x.Id == 3).TotalFloatWorkingDays);
    }

    [Fact]
    public void NegativeWorkingDayOffsetNormalizesBackwardFromHoliday()
    {
        var friday = new DateOnly(2027, 1, 1);
        var calendar = new ProjectWorkingCalendar([DayOfWeek.Friday]);
        Assert.Equal(new DateOnly(2026, 12, 31), calendar.AddWorkingDays(friday, -1));
        Assert.Equal(new DateOnly(2027, 1, 2), calendar.AddWorkingDays(friday, 0));
    }

    [Fact]
    public void NegativeLagUsesBackwardWorkingCalendar()
    {
        var start = new DateOnly(2027, 1, 2);
        var result = new ProjectSchedulingEngine().Calculate(
            [
                new ProjectScheduleActivity(1, "A", start, 2),
                new ProjectScheduleActivity(2, "B", start, 1)
            ],
            [new ProjectScheduleDependency(1, 2, ProjectDependencyType.FinishToStart, -1)],
            Calendar);
        Assert.Equal(new DateOnly(2027, 1, 3), result.Activities.Single(x => x.Id == 2).EarlyStart);
    }

    [Fact]
    public void WorkingDayExceptionOverridesWeekendRule()
    {
        var friday = new DateOnly(2027, 1, 1);
        var calendar = new ProjectWorkingCalendar([DayOfWeek.Friday], [], [friday]);
        Assert.True(calendar.IsWorkingDay(friday));
    }
    [Fact]
    public void RejectsCalendarWithNoWorkingWeekday()
    {
        Assert.Throws<ArgumentException>(() => new ProjectWorkingCalendar(Enum.GetValues<DayOfWeek>()));
    }
    [Fact]
    public void RejectsDependencyCycles()
    {
        var start = new DateOnly(2027, 1, 2);
        Assert.Throws<ArgumentException>(() => new ProjectSchedulingEngine().Calculate(
            [
                new ProjectScheduleActivity(1, "A", start, 1),
                new ProjectScheduleActivity(2, "B", start, 1)
            ],
            [
                new ProjectScheduleDependency(1, 2, ProjectDependencyType.FinishToStart),
                new ProjectScheduleDependency(2, 1, ProjectDependencyType.FinishToStart)
            ],
            Calendar));
    }

    [Fact]
    public void RejectsMissingActivityReferences()
    {
        var start = new DateOnly(2027, 1, 2);
        Assert.Throws<ArgumentException>(() => new ProjectSchedulingEngine().Calculate(
            [new ProjectScheduleActivity(1, "A", start, 1)],
            [new ProjectScheduleDependency(1, 99, ProjectDependencyType.FinishToStart)],
            Calendar));
    }
}
