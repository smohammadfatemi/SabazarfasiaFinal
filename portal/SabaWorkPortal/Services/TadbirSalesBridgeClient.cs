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
        CancellationToken cancellationToken)
    {
        if (db.CurrentCompanyId is not int companyId || companyId <= 0)
            return null;

        var connection = await db.CompanyIntegrationConnections.AsNoTracking()
            .SingleOrDefaultAsync(x => x.CompanyId == companyId
                && x.Kind == CompanyIntegrationKind.RestApi
                && x.Host == "192.168.10.18" && x.Port == 8085
                && x.IsEnabled && x.LastTestSucceeded == true, cancellationToken);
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
            "summary", "customers", "products", "orders", "invoices", "shipments", "receipts",
            "settlements", "returns", "installments", "contracts", "contract-items",
            "extra-costs", "tax-info", "invoice-items", "shipment-items",
            "order-invoice-links", "order-history", "price-lists", "discounts", "balances", "checks", "receipt-lines", "customer-discounts", "stock-orders"
        };
        if (!allowed.Contains(resource))
            throw new ArgumentOutOfRangeException(nameof(resource));

        var uri = new UriBuilder(healthUri.Scheme, healthUri.Host, healthUri.Port,
            "/api/v1/sales/" + resource)
        {
            Query = $"fiscalPeriodId={Math.Clamp(fiscalPeriodId, 1, short.MaxValue)}&page={Math.Max(1, page)}&pageSize={Math.Clamp(pageSize, 1, 200)}"
                + (string.IsNullOrWhiteSpace(search) ? "" : "&q=" + Uri.EscapeDataString(search.Trim()[..Math.Min(search.Trim().Length, 80)]))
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
