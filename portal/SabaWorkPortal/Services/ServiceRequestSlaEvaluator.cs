using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record ServiceRequestSlaEvaluation(
    DateTime FirstResponseDueAtUtc,
    DateTime ResolutionDueAtUtc,
    string FirstResponseStatus,
    string ResolutionStatus,
    bool IsBreached,
    DateTime NextDueAtUtc);

public static class ServiceRequestSlaEvaluator
{
    public static ServiceRequestSlaEvaluation Evaluate(
        ServiceRequest ticket,
        ServiceRequestSlaPolicy policy,
        DateTime? firstResponseAt,
        DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ArgumentNullException.ThrowIfNull(policy);

        var createdAtUtc = AsUtc(ticket.CreatedAt);
        var now = AsUtc(nowUtc);
        var firstResponseDue = createdAtUtc.AddMinutes(policy.FirstResponseTargetMinutes);
        var resolutionDue = createdAtUtc.AddMinutes(policy.ResolutionTargetMinutes);

        var responseAtUtc = firstResponseAt.HasValue ? AsUtc(firstResponseAt.Value) : (DateTime?)null;
        var firstResponseStatus = responseAtUtc is null
            ? (now > firstResponseDue ? "مهلت پاسخ نقض شده" : "در انتظار پاسخ")
            : (responseAtUtc <= firstResponseDue ? "پاسخ به‌موقع" : "پاسخ با تأخیر");

        var closedAtUtc = ticket.ClosedAt.HasValue ? AsUtc(ticket.ClosedAt.Value) : (DateTime?)null;
        var resolutionStatus = closedAtUtc.HasValue
            ? (closedAtUtc.Value <= resolutionDue ? "حل به‌موقع" : "حل با تأخیر")
            : (now <= resolutionDue ? "در مهلت حل" : "مهلت حل نقض شده");

        var responseBreached = responseAtUtc.HasValue
            ? responseAtUtc.Value > firstResponseDue
            : now > firstResponseDue;
        var resolutionBreached = closedAtUtc.HasValue
            ? closedAtUtc.Value > resolutionDue
            : now > resolutionDue;

        var nextDueAtUtc = responseAtUtc is null ? firstResponseDue : resolutionDue;
        return new ServiceRequestSlaEvaluation(
            firstResponseDue,
            resolutionDue,
            firstResponseStatus,
            resolutionStatus,
            responseBreached || resolutionBreached,
            nextDueAtUtc);
    }

    private static DateTime AsUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}