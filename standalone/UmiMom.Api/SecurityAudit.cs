using System.Security.Claims;
using System.Text.Json;

public sealed class UmiMomSecurityAuditEvent
{
    public long Id { get; set; }
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;
    public string EventType { get; set; } = "";
    public string? ActorUserId { get; set; }
    public string? ActorUserName { get; set; }
    public string? TargetUserId { get; set; }
    public string? TargetUserName { get; set; }
    public bool Succeeded { get; set; }
    public string? RemoteIp { get; set; }
    public string? UserAgent { get; set; }
    public string? DetailsJson { get; set; }
}

public static class UmiMomSecurityAudit
{
    public static async Task RecordAsync(UmiMomDbContext db, HttpContext context, string eventType,
        bool succeeded, string? targetUserId = null, string? targetUserName = null,
        object? details = null, CancellationToken ct = default)
    {
        var actorId = context.User.FindFirstValue(ClaimTypes.NameIdentifier);
        var actorName = context.User.Identity?.Name;
        db.SecurityAuditEvents.Add(new UmiMomSecurityAuditEvent
        {
            OccurredAtUtc = DateTime.UtcNow,
            EventType = eventType,
            ActorUserId = actorId,
            ActorUserName = actorName,
            TargetUserId = targetUserId,
            TargetUserName = targetUserName,
            Succeeded = succeeded,
            RemoteIp = context.Connection.RemoteIpAddress?.ToString(),
            UserAgent = context.Request.Headers.UserAgent.ToString() is { Length: > 0 } ua ? ua[..Math.Min(256, ua.Length)] : null,
            DetailsJson = details is null ? null : JsonSerializer.Serialize(details)
        });
        await db.SaveChangesAsync(ct);
    }
}
