using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ServiceRequestSlaEvaluatorTests
{
    private static readonly DateTime CreatedAtUtc = new(2026, 12, 6, 8, 0, 0, DateTimeKind.Utc);

    private static ServiceRequest CreateTicket(DateTime? closedAt = null) => new()
    {
        CreatedAt = CreatedAtUtc,
        Priority = TicketPriority.فوری,
        ClosedAt = closedAt
    };

    private static ServiceRequestSlaPolicy CreatePolicy() => new()
    {
        Priority = TicketPriority.فوری,
        FirstResponseTargetMinutes = 30,
        ResolutionTargetMinutes = 120,
        IsEnabled = true
    };

    [Fact]
    public void Evaluate_BeforeDeadlines_ReturnsWaitingAndNotBreached()
    {
        var result = ServiceRequestSlaEvaluator.Evaluate(
            CreateTicket(), CreatePolicy(), null, CreatedAtUtc.AddMinutes(20));

        Assert.Equal("در انتظار پاسخ", result.FirstResponseStatus);
        Assert.Equal("در مهلت حل", result.ResolutionStatus);
        Assert.False(result.IsBreached);
        Assert.Equal(CreatedAtUtc.AddMinutes(30), result.NextDueAtUtc);
    }

    [Fact]
    public void Evaluate_MissingFirstResponseAfterDeadline_FlagsBreach()
    {
        var result = ServiceRequestSlaEvaluator.Evaluate(
            CreateTicket(), CreatePolicy(), null, CreatedAtUtc.AddMinutes(31));

        Assert.Equal("مهلت پاسخ نقض شده", result.FirstResponseStatus);
        Assert.True(result.IsBreached);
    }

    [Fact]
    public void Evaluate_LateFirstResponse_FlagsBreachEvenIfResolutionStillInTime()
    {
        var result = ServiceRequestSlaEvaluator.Evaluate(
            CreateTicket(), CreatePolicy(), CreatedAtUtc.AddMinutes(35), CreatedAtUtc.AddMinutes(40));

        Assert.Equal("پاسخ با تأخیر", result.FirstResponseStatus);
        Assert.Equal("در مهلت حل", result.ResolutionStatus);
        Assert.True(result.IsBreached);
        Assert.Equal(CreatedAtUtc.AddMinutes(120), result.NextDueAtUtc);
    }

    [Fact]
    public void Evaluate_ResolutionOverdueWithoutClosure_FlagsBreach()
    {
        var result = ServiceRequestSlaEvaluator.Evaluate(
            CreateTicket(), CreatePolicy(), CreatedAtUtc.AddMinutes(10), CreatedAtUtc.AddMinutes(121));

        Assert.Equal("مهلت حل نقض شده", result.ResolutionStatus);
        Assert.True(result.IsBreached);
    }

    [Fact]
    public void Evaluate_ClosedOnTime_IsNotBreached()
    {
        var result = ServiceRequestSlaEvaluator.Evaluate(
            CreateTicket(CreatedAtUtc.AddMinutes(100)),
            CreatePolicy(),
            CreatedAtUtc.AddMinutes(10),
            CreatedAtUtc.AddMinutes(150));

        Assert.Equal("حل به‌موقع", result.ResolutionStatus);
        Assert.False(result.IsBreached);
    }
}