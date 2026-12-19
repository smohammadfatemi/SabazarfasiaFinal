using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

public sealed record AuditedVarianceResolution(
    string Status, string Note, string Reference, int? JournalId, string UserId, DateTime OccurredAtUtc);

public sealed class AuditedVarianceResolutionService(PortalDbContext db)
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public async Task<AuditedVarianceResolution> SetAsync(
        int companyId, int fiscalYear, string figureKey, bool resolved,
        string? note, string? reference, string userId, CancellationToken ct = default)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        if (fiscalYear is < 1300 or > 1500) throw new ArgumentOutOfRangeException(nameof(fiscalYear));
        if (!AuditedExcelTemplateService.FigureDefinitions.Any(x => x.Key == figureKey))
            throw new ArgumentException("Unknown audited figure key.", nameof(figureKey));

        var cleanNote = note?.Trim() ?? "";
        var cleanReference = reference?.Trim() ?? "";
        if (resolved && (string.IsNullOrWhiteSpace(cleanNote) || string.IsNullOrWhiteSpace(cleanReference)))
            throw new ArgumentException("A resolution note and supporting reference are required.");
        if (cleanNote.Length > 1000 || cleanReference.Length > 200)
            throw new ArgumentException("Resolution note or reference exceeds the permitted length.");

        int? journalId = null;
        if (!string.IsNullOrWhiteSpace(cleanReference))
        {
            journalId = await db.FinanceJournals.AsNoTracking()
                .Where(x => x.CompanyId == companyId && x.Number == cleanReference)
                .Select(x => (int?)x.Id).FirstOrDefaultAsync(ct);
        }

        var entityId = $"{fiscalYear}:{figureKey}";
        var previousValue = await db.FinanceAuditEvents.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EntityType == "AuditedVariance" && x.EntityId == entityId)
            .OrderByDescending(x => x.OccurredAtUtc)
            .Select(x => x.NewValue).FirstOrDefaultAsync(ct);
        var payload = JsonSerializer.Serialize(new { note = cleanNote, reference = cleanReference, journalId }, JsonOptions);
        var safeUserId = string.IsNullOrWhiteSpace(userId) ? "unknown" : userId.Trim();
        if (safeUserId.Length > 450) safeUserId = safeUserId[..450];
        var occurredAt = DateTime.UtcNow;

        db.FinanceAuditEvents.Add(new FinanceAuditEvent
        {
            CompanyId = companyId,
            EntityType = "AuditedVariance",
            EntityId = entityId,
            ActionKey = resolved ? "VarianceResolved" : "VarianceReopened",
            PreviousValue = previousValue,
            NewValue = payload,
            UserId = safeUserId,
            OccurredAtUtc = occurredAt
        });
        await db.SaveChangesAsync(ct);

        return new AuditedVarianceResolution(resolved ? "Resolved" : "Open",
            cleanNote, cleanReference, journalId, safeUserId, occurredAt);
    }

    public async Task<IReadOnlyDictionary<string, AuditedVarianceResolution>> GetLatestForYearAsync(
        int companyId, int fiscalYear, CancellationToken ct = default)
    {
        if (companyId <= 0) throw new ArgumentOutOfRangeException(nameof(companyId));
        if (fiscalYear is < 1300 or > 1500) throw new ArgumentOutOfRangeException(nameof(fiscalYear));

        var entityIds = AuditedExcelTemplateService.FigureDefinitions
            .Select(x => $"{fiscalYear}:{x.Key}").ToArray();
        var events = await db.FinanceAuditEvents.AsNoTracking()
            .Where(x => x.CompanyId == companyId && x.EntityType == "AuditedVariance" &&
                entityIds.Contains(x.EntityId))
            .OrderBy(x => x.OccurredAtUtc).ThenBy(x => x.Id)
            .Select(x => new { x.EntityId, x.ActionKey, x.NewValue, x.UserId, x.OccurredAtUtc })
            .ToListAsync(ct);

        var prefix = fiscalYear.ToString(System.Globalization.CultureInfo.InvariantCulture) + ":";
        var latest = events.GroupBy(x => x.EntityId, StringComparer.Ordinal).Select(group => group.Last());
        var result = new Dictionary<string, AuditedVarianceResolution>(StringComparer.Ordinal);
        foreach (var item in latest)
        {
            var key = item.EntityId.StartsWith(prefix, StringComparison.Ordinal)
                ? item.EntityId[prefix.Length..] : "";
            if (string.IsNullOrWhiteSpace(key)) continue;

            var note = "";
            var reference = "";
            int? journalId = null;
            if (!string.IsNullOrWhiteSpace(item.NewValue))
            {
                try
                {
                    using var payload = JsonDocument.Parse(item.NewValue);
                    var root = payload.RootElement;
                    if (root.TryGetProperty("note", out var noteElement)) note = noteElement.GetString() ?? "";
                    if (root.TryGetProperty("reference", out var referenceElement)) reference = referenceElement.GetString() ?? "";
                    if (root.TryGetProperty("journalId", out var journalElement) &&
                        journalElement.ValueKind == JsonValueKind.Number && journalElement.TryGetInt32(out var id))
                        journalId = id;
                }
                catch (JsonException) { }
            }

            result[key] = new AuditedVarianceResolution(
                item.ActionKey == "VarianceResolved" ? "Resolved" : "Open",
                note, reference, journalId, item.UserId, item.OccurredAtUtc);
        }
        return result;
    }
}
