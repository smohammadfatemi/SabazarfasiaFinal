using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProjectResourceLevelingEngineTests
{
    private static readonly ProjectWorkingCalendar Calendar = new();

    [Fact]
    public void DelaysOverAllocatedTasksToNextAvailableWorkingDay()
    {
        var start = new DateOnly(2027, 1, 2);
        var result = new ProjectResourceLevelingEngine().Level(
            [
                new ProjectScheduleActivity(1, "A", start, 1),
                new ProjectScheduleActivity(2, "B", start, 1)
            ],
            [],
            new Dictionary<int, int> { [10] = 100 },
            [
                new ProjectTaskResourceDemand(1, 10, 100),
                new ProjectTaskResourceDemand(2, 10, 100)
            ],
            Calendar);

        Assert.Equal(start, result.Activities.Single(x => x.Schedule.Id == 1).Schedule.EarlyStart);
        Assert.Equal(new DateOnly(2027, 1, 3), result.Activities.Single(x => x.Schedule.Id == 2).Schedule.EarlyStart);
        Assert.Equal(1, result.Activities.Single(x => x.Schedule.Id == 2).ResourceDelayWorkingDays);
    }

    [Fact]
    public void AllowsParallelHalfCapacityAssignments()
    {
        var start = new DateOnly(2027, 1, 2);
        var result = new ProjectResourceLevelingEngine().Level(
            [
                new ProjectScheduleActivity(1, "A", start, 2),
                new ProjectScheduleActivity(2, "B", start, 2)
            ],
            [],
            new Dictionary<int, int> { [10] = 100 },
            [
                new ProjectTaskResourceDemand(1, 10, 50),
                new ProjectTaskResourceDemand(2, 10, 50)
            ],
            Calendar);

        Assert.All(result.Activities, x => Assert.Equal(start, x.Schedule.EarlyStart));
        Assert.All(result.Activities, x => Assert.Equal(0, x.ResourceDelayWorkingDays));
    }

    [Fact]
    public void RejectsDemandAboveResourceCapacity()
    {
        var start = new DateOnly(2027, 1, 2);
        Assert.Throws<ArgumentException>(() => new ProjectResourceLevelingEngine().Level(
            [new ProjectScheduleActivity(1, "A", start, 1)],
            [],
            new Dictionary<int, int> { [10] = 50 },
            [new ProjectTaskResourceDemand(1, 10, 100)],
            Calendar));
    }
}
