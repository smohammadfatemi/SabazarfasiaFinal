using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

[Collection("UMIMOM environment")]
public sealed class MaterialReservationApiIntegrationTests : IAsyncLifetime
{
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), "umi-mom-reservation-" + Guid.NewGuid().ToString("N"));
    private readonly string? _previousMode = Environment.GetEnvironmentVariable("UMIMOM_MODE");
    private readonly string? _previousDataDirectory = Environment.GetEnvironmentVariable("UMIMOM_DATA_DIR");
    private readonly string? _previousUser = Environment.GetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER");
    private readonly string? _previousPassword = Environment.GetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD");
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("UMIMOM_MODE", "Standalone");
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", _dataDirectory);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER", "reservation-admin");
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD", "Reservation-Admin-Password-2026!");
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await RefreshCsrfAsync();
        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new { userName = "reservation-admin", password = "Reservation-Admin-Password-2026!", rememberMe = true });
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        SqliteConnection.ClearAllPools();
        Environment.SetEnvironmentVariable("UMIMOM_MODE", _previousMode);
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", _previousDataDirectory);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER", _previousUser);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD", _previousPassword);
        if (Directory.Exists(_dataDirectory))
        {
            try { Directory.Delete(_dataDirectory, recursive: true); }
            catch (IOException) { }
        }
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Reserves_Released_Lots_Fifo_Rejects_Shortage_And_Releases_Batch()
    {
        var projectId = await CreateProjectAsync("RESERVE-001");
        var productId = await CreateItemAsync(projectId, "FG-RESERVE", "Finished product", "FinishedProduct", "PCS");
        var rawId = await CreateItemAsync(projectId, "RM-RESERVE", "Raw material", "RawMaterial", "KG");

        var bomResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms",
            new { productItemId = productId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "1405/09/01" });
        Assert.Equal(HttpStatusCode.Created, bomResponse.StatusCode);
        using var bomJson = JsonDocument.Parse(await bomResponse.Content.ReadAsStringAsync());
        var bomId = bomJson.RootElement.GetProperty("id").GetGuid();
        var line = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/lines",
            new { componentItemId = rawId, quantityPerOutput = 1m, scrapAllowancePercent = 0m });
        Assert.Equal(HttpStatusCode.Created, line.StatusCode);
        var approve = await _client.PostAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approve.StatusCode);

        var lotA = await ReceiveAndReleaseLotAsync(projectId, rawId, "LOT-A", 6m, "1405/09/01");
        var lotB = await ReceiveAndReleaseLotAsync(projectId, rawId, "LOT-B", 8m, "1405/09/10");

        var reserve = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/inventory/reservations",
            new { productItemId = productId, outputQuantity = 10m, effectiveOnJalali = "1405/09/30", referenceCode = "WO-001" });
        Assert.Equal(HttpStatusCode.Created, reserve.StatusCode);
        using var reserveJson = JsonDocument.Parse(await reserve.Content.ReadAsStringAsync());
        var batchId = reserveJson.RootElement.GetProperty("reservationBatchId").GetGuid();
        var allocations = reserveJson.RootElement.GetProperty("reservations").EnumerateArray().ToArray();
        Assert.Equal(2, allocations.Length);
        Assert.Equal("LOT-A", allocations[0].GetProperty("lotCode").GetString());
        Assert.Equal(6m, allocations[0].GetProperty("quantity").GetDecimal());
        Assert.Equal("LOT-B", allocations[1].GetProperty("lotCode").GetString());
        Assert.Equal(4m, allocations[1].GetProperty("quantity").GetDecimal());

        var lotsAfterReserve = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/inventory/lots?itemId={rawId}");
        Assert.Equal(6m, Assert.Single(lotsAfterReserve!, x => x.GetProperty("lotCode").GetString() == "LOT-A").GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(4m, Assert.Single(lotsAfterReserve!, x => x.GetProperty("lotCode").GetString() == "LOT-B").GetProperty("reservedQuantity").GetDecimal());

        var shortage = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/inventory/reservations",
            new { productItemId = productId, outputQuantity = 5m, effectiveOnJalali = "1405/09/30", referenceCode = "WO-002" });
        Assert.Equal(HttpStatusCode.Conflict, shortage.StatusCode);
        var lotsAfterRejectedReserve = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/inventory/lots?itemId={rawId}");
        Assert.Equal(6m, Assert.Single(lotsAfterRejectedReserve!, x => x.GetProperty("lotCode").GetString() == "LOT-A").GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(4m, Assert.Single(lotsAfterRejectedReserve!, x => x.GetProperty("lotCode").GetString() == "LOT-B").GetProperty("reservedQuantity").GetDecimal());

        var release = await _client.PostAsJsonAsync(
            $"/api/umi-mom/projects/{projectId}/inventory/reservations/{batchId}/release",
            new { referenceCode = "WO-001-CANCEL", notes = "Production order cancelled during staging test." });
        Assert.Equal(HttpStatusCode.OK, release.StatusCode);
        using var releaseJson = JsonDocument.Parse(await release.Content.ReadAsStringAsync());
        Assert.Equal(2, releaseJson.RootElement.GetProperty("releasedCount").GetInt32());
        Assert.Equal(10m, releaseJson.RootElement.GetProperty("releasedQuantity").GetDecimal());

        var lotsAfterRelease = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/inventory/lots?itemId={rawId}");
        Assert.Equal(0m, Assert.Single(lotsAfterRelease!, x => x.GetProperty("lotCode").GetString() == "LOT-A").GetProperty("reservedQuantity").GetDecimal());
        Assert.Equal(0m, Assert.Single(lotsAfterRelease!, x => x.GetProperty("lotCode").GetString() == "LOT-B").GetProperty("reservedQuantity").GetDecimal());

        var mrp = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/mrp/net-requirements",
            new { productItemId = productId, outputQuantity = 10m, effectiveOnJalali = "1405/09/30" });
        Assert.Equal(HttpStatusCode.OK, mrp.StatusCode);
        using var mrpJson = JsonDocument.Parse(await mrp.Content.ReadAsStringAsync());
        Assert.True(mrpJson.RootElement.GetProperty("isMaterialFeasible").GetBoolean());

        var movements = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/inventory/lots/{lotA}/movements");
        Assert.Equal(4, movements!.Length);
        Assert.Contains(movements, x => x.GetProperty("movementType").GetString() == "RESERVATION");
        Assert.Contains(movements, x => x.GetProperty("movementType").GetString() == "RESERVATIONRELEASE");

        var activeReservations = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/inventory/reservations");
        Assert.Empty(activeReservations!);
        var secondRelease = await _client.PostAsJsonAsync(
            $"/api/umi-mom/projects/{projectId}/inventory/reservations/{batchId}/release",
            new { referenceCode = "WO-001-CANCEL-2", notes = "Idempotency check." });
        Assert.Equal(HttpStatusCode.NotFound, secondRelease.StatusCode);
    }

    private async Task<Guid> CreateProjectAsync(string code)
    {
        var response = await _client.PostAsJsonAsync("/api/umi-mom/projects", new
        {
            code, title = "Material reservation test", currencyCode = "IRR",
            horizonPeriods = 12, discountRatePerPeriod = 0.02m, cvarConfidence = 0.95m,
            openingAvailableCash = 0m, assumptionsJson = "{}",
            financeRatePerPeriod = 0.01m, reinvestmentRatePerPeriod = 0.01m, taxRate = 0m
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateItemAsync(Guid projectId, string code, string name, string itemType, string unitCode)
    {
        var response = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/items",
            new { code, name, itemType, unitCode, specification = "Reservation integration test" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    private async Task<Guid> ReceiveAndReleaseLotAsync(Guid projectId, Guid itemId, string lotCode, decimal quantity, string receivedOn)
    {
        var receipt = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/inventory/receipts",
            new { itemId, lotCode, warehouseCode = "WH-01", quantity, unitCost = 100m, receivedOnJalali = receivedOn, expiresOnJalali = "1406/09/30" });
        Assert.Equal(HttpStatusCode.Created, receipt.StatusCode);
        using var receiptJson = JsonDocument.Parse(await receipt.Content.ReadAsStringAsync());
        var lotId = receiptJson.RootElement.GetProperty("id").GetGuid();
        var quality = await _client.PutAsJsonAsync($"/api/umi-mom/projects/{projectId}/inventory/lots/{lotId}/quality",
            new { qualityStatus = "Released", referenceCode = "QC-" + lotCode, notes = "Incoming inspection passed." });
        Assert.Equal(HttpStatusCode.OK, quality.StatusCode);
        return lotId;
    }

    private async Task RefreshCsrfAsync()
    {
        var csrf = await _client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        var token = csrf.GetProperty("requestToken").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        _client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", token);
    }
}
