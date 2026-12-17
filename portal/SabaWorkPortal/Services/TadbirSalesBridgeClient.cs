using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;

namespace SabaWorkPortal.Services;

/// <summary>Reads live sales records from the allow-listed, read-only Tadbir bridge.</summary>
public sealed class TadbirSalesBridgeClient(
    PortalDbContext db,
    CompanyIntegrationSecretProtector secrets,
    HttpClient http)
{
    public async Task<JsonDocument?> GetAsync(
        string resource,
        int fiscalPeriodId,
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken,
        int? throughMonth = null,
        int? fiscalYear = null)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0)
            return null;

        var connection = await db.CompanyIntegrationConnections.AsNoTracking()
            .Where(x => x.CompanyId == companyId
                && x.Kind == CompanyIntegrationKind.RestApi
                && x.Name == "وب‌سرویس زنده فروش تدبیر"
                && x.IsEnabled && x.LastTestSucceeded == true)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .FirstOrDefaultAsync(cancellationToken);
        if (connection is null || !Uri.TryCreate(connection.EndpointUrl, UriKind.Absolute, out var healthUri))
            return null;

        string? secret = null;
        if (connection.AuthMode == CompanyIntegrationAuthMode.Bearer)
        {
            secret = secrets.TryUnprotect(connection.ProtectedSecret);
            if (string.IsNullOrWhiteSpace(secret))
                return null;
        }

        var allowed = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "summary", "management", "customers", "products", "orders", "invoices", "shipments", "receipts",
            "settlements", "returns", "installments", "contracts", "contract-items",
            "extra-costs", "tax-info", "invoice-items", "shipment-items",
            "order-invoice-links", "order-history", "price-lists", "discounts", "balances", "checks", "receipt-lines", "customer-discounts", "stock-orders"
        };
        if (!allowed.Contains(resource))
            throw new ArgumentOutOfRangeException(nameof(resource));

        var temporaryTadbirHttp = healthUri.Scheme == Uri.UriSchemeHttp
            && healthUri.Host == "192.168.10.18" && healthUri.Port == 8085
            && healthUri.AbsolutePath == "/health";
        if (healthUri.Scheme != Uri.UriSchemeHttps && !temporaryTadbirHttp)
            return null;
        // The temporary internal HTTP bridge is restricted by its own Portal-IP allowlist.
        // None authentication is valid for this exact private endpoint; Bearer remains used when configured.

        var configuredPath = healthUri.AbsolutePath.TrimEnd('/');
        var apiRootPath = configuredPath.EndsWith("/health", StringComparison.OrdinalIgnoreCase)
            ? configuredPath[..^"/health".Length]
            : configuredPath;
        var apiBase = new UriBuilder(healthUri.Scheme, healthUri.Host, healthUri.Port,
            apiRootPath.TrimEnd('/') + "/").Uri;
        var uri = new UriBuilder(new Uri(apiBase, "api/v1/sales/" + resource))
        {
            Query = $"fiscalPeriodId={Math.Clamp(fiscalPeriodId, 1, short.MaxValue)}&page={Math.Max(1, page)}&pageSize={Math.Clamp(pageSize, 1, 200)}"
                + (string.IsNullOrWhiteSpace(search) ? "" : "&q=" + Uri.EscapeDataString(search.Trim()[..Math.Min(search.Trim().Length, 80)]))
                + (resource == "management" && throughMonth is int month ? "&throughMonth=" + Math.Clamp(month, 1, 12) : "")
                + (resource == "management" && fiscalYear is int year ? "&fiscalYear=" + Math.Clamp(year, 1300, 1600) : "")
        }.Uri;

        using var request = new HttpRequestMessage(HttpMethod.Get, uri);
        if (!string.IsNullOrWhiteSpace(secret))
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", secret);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        using var response = await http.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        if (!response.IsSuccessStatusCode)
            return null;

        await using var stream = await response.Content.ReadAsStreamAsync(cancellationToken);
        return await JsonDocument.ParseAsync(stream, cancellationToken: cancellationToken);
    }

    public static IReadOnlyList<JsonElement> ReadItems(JsonDocument? document)
    {
        if (document is null || !document.RootElement.TryGetProperty("items", out var items)
            || items.ValueKind != JsonValueKind.Array)
            return [];
        return items.EnumerateArray().Select(x => x.Clone()).ToArray();
    }
}
