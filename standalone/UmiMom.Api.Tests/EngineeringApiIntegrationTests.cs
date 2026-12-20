using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Xunit;

[Collection("UMIMOM environment")]
public sealed class EngineeringApiIntegrationTests : IAsyncLifetime
{
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), "umi-mom-engineering-" + Guid.NewGuid().ToString("N"));
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", _dataDirectory);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER", "engineering-admin");
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD", "Engineering-Admin-Password-2026!");
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await RefreshCsrfAsync();
        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("engineering-admin", "Engineering-Admin-Password-2026!", true));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        _factory.Dispose();
        SqliteConnection.ClearAllPools();
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", null);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER", null);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD", null);
        if (Directory.Exists(_dataDirectory))
        {
            try { Directory.Delete(_dataDirectory, recursive: true); }
            catch (IOException) { }
        }
        await Task.CompletedTask;
    }

    [Fact]
    public async Task Creates_Approves_And_Protects_ProjectScoped_Multilevel_Bom()
    {
        var projectId = await CreateProjectAsync("ENG-001");
        var rawId = await CreateItemAsync(projectId, "AL-RAW", "آلومینیوم", "RawMaterial", "KG");
        var itemUpdate = await _client.PutAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/items/{rawId}",
            new { name = "آلومینیوم آلیاژی", unitCode = "KG", specification = "گرید 6061", isActive = true });
        Assert.Equal(HttpStatusCode.OK, itemUpdate.StatusCode);
        var semiId = await CreateItemAsync(projectId, "BODY-SF", "بدنه نیمه‌ساخته", "SemiFinished", "PCS");
        var productId = await CreateItemAsync(projectId, "POT-FG", "ظرف نچسب", "FinishedProduct", "PCS");

        var bomResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms",
            new { productItemId = productId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.Created, bomResponse.StatusCode);
        using var bomJson = JsonDocument.Parse(await bomResponse.Content.ReadAsStringAsync());
        var bomId = bomJson.RootElement.GetProperty("id").GetGuid();

        var line = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/lines",
            new { componentItemId = rawId, quantityPerOutput = 0.82m, scrapAllowancePercent = 2.5m });
        Assert.Equal(HttpStatusCode.Created, line.StatusCode);
        var productSemiLine = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/lines",
            new { componentItemId = semiId, quantityPerOutput = 1m, scrapAllowancePercent = 0m });
        Assert.Equal(HttpStatusCode.Created, productSemiLine.StatusCode);

        var boms = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/engineering/boms");
        var savedBom = Assert.Single(boms!);
        Assert.Equal("V1", savedBom.GetProperty("version").GetString());
        Assert.Equal("۱۴۰۵/۰۹/۰۱", savedBom.GetProperty("effectiveFromJalali").GetString());
        Assert.Equal(2, savedBom.GetProperty("lines").GetArrayLength());

        var approved = await _client.PostAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approved.StatusCode);
        using var approvedJson = JsonDocument.Parse(await approved.Content.ReadAsStringAsync());
        Assert.Equal("APPROVED", approvedJson.RootElement.GetProperty("status").GetString());

        var immutable = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/lines",
            new { componentItemId = rawId, quantityPerOutput = 0.1m, scrapAllowancePercent = 0m });
        Assert.Equal(HttpStatusCode.Conflict, immutable.StatusCode);

        var semiBomResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms",
            new { productItemId = semiId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.Created, semiBomResponse.StatusCode);
        using var semiBomJson = JsonDocument.Parse(await semiBomResponse.Content.ReadAsStringAsync());
        var semiBomId = semiBomJson.RootElement.GetProperty("id").GetGuid();
        var semiBomLine = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{semiBomId}/lines",
            new { componentItemId = rawId, quantityPerOutput = 0.2m, scrapAllowancePercent = 10m });
        Assert.Equal(HttpStatusCode.Created, semiBomLine.StatusCode);
        var semiApproval = await _client.PostAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{semiBomId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, semiApproval.StatusCode);

        var explosion = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/explode",
            new { outputQuantity = 10m, effectiveOnJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.OK, explosion.StatusCode);
        using var explosionJson = JsonDocument.Parse(await explosion.Content.ReadAsStringAsync());
        var requirements = explosionJson.RootElement.GetProperty("requirements");
        var rawRequirement = requirements.EnumerateArray().Single(x => x.GetProperty("itemId").GetGuid() == rawId);
        var semiRequirement = requirements.EnumerateArray().Single(x => x.GetProperty("itemId").GetGuid() == semiId);
        Assert.Equal(10.605m, rawRequirement.GetProperty("requiredQuantity").GetDecimal());
        Assert.Equal(10m, semiRequirement.GetProperty("requiredQuantity").GetDecimal());

        var cycleSemiId = await CreateItemAsync(projectId, "CYCLE-SF", "نیمه‌ساخته چرخه", "SemiFinished", "PCS");
        var cycleProductId = await CreateItemAsync(projectId, "CYCLE-FG", "محصول چرخه", "FinishedProduct", "PCS");
        var cycleProductBomResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms",
            new { productItemId = cycleProductId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.Created, cycleProductBomResponse.StatusCode);
        using var cycleProductBomJson = JsonDocument.Parse(await cycleProductBomResponse.Content.ReadAsStringAsync());
        var cycleProductBomId = cycleProductBomJson.RootElement.GetProperty("id").GetGuid();
        var cycleProductLine = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{cycleProductBomId}/lines",
            new { componentItemId = cycleSemiId, quantityPerOutput = 1m, scrapAllowancePercent = 0m });
        Assert.Equal(HttpStatusCode.Created, cycleProductLine.StatusCode);
        var cycleProductApproval = await _client.PostAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{cycleProductBomId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, cycleProductApproval.StatusCode);

        var cycleBomResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms",
            new { productItemId = cycleSemiId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.Created, cycleBomResponse.StatusCode);
        using var cycleBomJson = JsonDocument.Parse(await cycleBomResponse.Content.ReadAsStringAsync());
        var cycleBomId = cycleBomJson.RootElement.GetProperty("id").GetGuid();
        var cycleLine = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{cycleBomId}/lines",
            new { componentItemId = cycleProductId, quantityPerOutput = 1m, scrapAllowancePercent = 0m });
        Assert.Equal(HttpStatusCode.Created, cycleLine.StatusCode);
        var cycleApproval = await _client.PostAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{cycleBomId}/approve", null);
        Assert.Equal(HttpStatusCode.Conflict, cycleApproval.StatusCode);
    }

    [Fact]
    public async Task WorkCenters_Routings_And_CapacityCheck_Aggregate_Shared_Resource_Load()
    {
        var projectId = await CreateProjectAsync("ROUTE-001");
        var productId = await CreateItemAsync(projectId, "POT-ROUTE", "ظرف برنامه‌ریزی", "FinishedProduct", "PCS");
        var centerResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/production/work-centers",
            new { code = "PRESS-01", name = "پرس شکل‌دهی", availableMinutesPerShift = 480,
                shiftsPerDay = 2, efficiencyPercent = 85m });
        Assert.Equal(HttpStatusCode.Created, centerResponse.StatusCode);
        using var centerJson = JsonDocument.Parse(await centerResponse.Content.ReadAsStringAsync());
        var centerId = centerJson.RootElement.GetProperty("id").GetGuid();

        var firstRouteResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/production/routings",
            new { productItemId = productId, workCenterId = centerId, sequence = 1,
                operationCode = "FORM", operationName = "شکل‌دهی", setupMinutes = 30m,
                runMinutesPerUnit = 15m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱", effectiveToJalali = (string?)null });
        Assert.Equal(HttpStatusCode.Created, firstRouteResponse.StatusCode);

        var secondRouteResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/production/routings",
            new { productItemId = productId, workCenterId = centerId, sequence = 2,
                operationCode = "TRIM", operationName = "لبه‌گیری", setupMinutes = 10m,
                runMinutesPerUnit = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱", effectiveToJalali = (string?)null });
        Assert.Equal(HttpStatusCode.Created, secondRouteResponse.StatusCode);
        using var secondRouteJson = JsonDocument.Parse(await secondRouteResponse.Content.ReadAsStringAsync());
        var secondRouteId = secondRouteJson.RootElement.GetProperty("id").GetGuid();

        var capacity = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/production/capacity-check",
            new { productItemId = productId, outputQuantity = 100m, planningDays = 2,
                effectiveOnJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.OK, capacity.StatusCode);
        using var capacityJson = JsonDocument.Parse(await capacity.Content.ReadAsStringAsync());
        Assert.False(capacityJson.RootElement.GetProperty("isFeasible").GetBoolean());
        var centerLoad = Assert.Single(capacityJson.RootElement.GetProperty("workCenters").EnumerateArray());
        Assert.Equal(1640m, centerLoad.GetProperty("requiredMinutes").GetDecimal());
        Assert.Equal(8m, centerLoad.GetProperty("shortfallMinutes").GetDecimal());

        var routeUpdate = await _client.PutAsJsonAsync($"/api/umi-mom/projects/{projectId}/production/routings/{secondRouteId}",
            new { workCenterId = centerId, operationCode = "TRIM", operationName = "لبه‌گیری",
                setupMinutes = 10m, runMinutesPerUnit = 0.9m,
                effectiveFromJalali = "۱۴۰۵/۰۹/۰۱", effectiveToJalali = (string?)null, isActive = true });
        Assert.Equal(HttpStatusCode.OK, routeUpdate.StatusCode);

        var recalculated = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/production/capacity-check",
            new { productItemId = productId, outputQuantity = 100m, planningDays = 2,
                effectiveOnJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.OK, recalculated.StatusCode);
        using var recalculatedJson = JsonDocument.Parse(await recalculated.Content.ReadAsStringAsync());
        Assert.True(recalculatedJson.RootElement.GetProperty("isFeasible").GetBoolean());
        var routings = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/production/routings?productItemId={productId}");
        Assert.Equal(2, routings!.Length);
    }

    [Fact]
    public async Task MRP_Nets_MultiLevel_Gross_Requirements_Against_Released_Unexpired_Lots()
    {
        var projectId = await CreateProjectAsync("MRP-001");
        var rawId = await CreateItemAsync(projectId, "AL-MRP", "آلومینیوم MRP", "RawMaterial", "KG");
        var productId = await CreateItemAsync(projectId, "POT-MRP", "ظرف MRP", "FinishedProduct", "PCS");

        var bomResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms",
            new { productItemId = productId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.Created, bomResponse.StatusCode);
        using var bomJson = JsonDocument.Parse(await bomResponse.Content.ReadAsStringAsync());
        var bomId = bomJson.RootElement.GetProperty("id").GetGuid();
        var line = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/lines",
            new { componentItemId = rawId, quantityPerOutput = 0.82m, scrapAllowancePercent = 2.5m });
        Assert.Equal(HttpStatusCode.Created, line.StatusCode);
        var approval = await _client.PostAsync($"/api/umi-mom/projects/{projectId}/engineering/boms/{bomId}/approve", null);
        Assert.Equal(HttpStatusCode.OK, approval.StatusCode);

        async Task<Guid> ReceiveLot(string code, decimal quantity, string received, string expiry)
        {
            var response = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/inventory/receipts",
                new { itemId = rawId, lotCode = code, warehouseCode = "MAIN", quantity, unitCost = 125m,
                    receivedOnJalali = received, expiresOnJalali = expiry });
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
            Assert.Equal("QUARANTINE", json.RootElement.GetProperty("qualityStatus").GetString());
            return json.RootElement.GetProperty("id").GetGuid();
        }

        async Task ReleaseLot(Guid lotId, string reference)
        {
            var response = await _client.PutAsJsonAsync($"/api/umi-mom/projects/{projectId}/inventory/lots/{lotId}/quality",
                new { qualityStatus = "Released", referenceCode = reference, notes = "تأیید کنترل کیفیت" });
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        }

        var validLot = await ReceiveLot("AL-LOT-VALID", 8m, "۱۴۰۵/۰۹/۰۱", "۱۴۰۶/۰۹/۰۱");
        var expiredLot = await ReceiveLot("AL-LOT-EXPIRED", 10m, "۱۴۰۵/۰۸/۰۱", "۱۴۰۵/۰۸/۳۰");
        var extraLot = await ReceiveLot("AL-LOT-EXTRA", 0.5m, "۱۴۰۵/۰۹/۰۱", "۱۴۰۶/۰۹/۰۱");

        var netBeforeRelease = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/mrp/net-requirements",
            new { productItemId = productId, outputQuantity = 10m, effectiveOnJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.OK, netBeforeRelease.StatusCode);
        using var quarantinedJson = JsonDocument.Parse(await netBeforeRelease.Content.ReadAsStringAsync());
        Assert.False(quarantinedJson.RootElement.GetProperty("isMaterialFeasible").GetBoolean());
        var quarantinedRequirement = Assert.Single(quarantinedJson.RootElement.GetProperty("requirements").EnumerateArray());
        Assert.Equal(0m, quarantinedRequirement.GetProperty("availableReleasedQuantity").GetDecimal());
        Assert.Equal(8.405m, quarantinedRequirement.GetProperty("netShortage").GetDecimal());

        await ReleaseLot(validLot, "QC-AL-001");
        await ReleaseLot(expiredLot, "QC-AL-002");
        var netAfterRelease = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/mrp/net-requirements",
            new { productItemId = productId, outputQuantity = 10m, effectiveOnJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.OK, netAfterRelease.StatusCode);
        using var partialJson = JsonDocument.Parse(await netAfterRelease.Content.ReadAsStringAsync());
        var partialRequirement = Assert.Single(partialJson.RootElement.GetProperty("requirements").EnumerateArray());
        Assert.Equal(8m, partialRequirement.GetProperty("availableReleasedQuantity").GetDecimal());
        Assert.Equal(0.405m, partialRequirement.GetProperty("netShortage").GetDecimal());
        Assert.Single(partialRequirement.GetProperty("eligibleLots").EnumerateArray());

        await ReleaseLot(extraLot, "QC-AL-003");
        var netCovered = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/mrp/net-requirements",
            new { productItemId = productId, outputQuantity = 10m, effectiveOnJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.OK, netCovered.StatusCode);
        using var coveredJson = JsonDocument.Parse(await netCovered.Content.ReadAsStringAsync());
        Assert.True(coveredJson.RootElement.GetProperty("isMaterialFeasible").GetBoolean());
        var coveredRequirement = Assert.Single(coveredJson.RootElement.GetProperty("requirements").EnumerateArray());
        Assert.Equal(8.5m, coveredRequirement.GetProperty("availableReleasedQuantity").GetDecimal());
        Assert.Equal(0m, coveredRequirement.GetProperty("netShortage").GetDecimal());

        var movements = await _client.GetFromJsonAsync<JsonElement[]>($"/api/umi-mom/projects/{projectId}/inventory/lots/{validLot}/movements");
        Assert.Equal(2, movements!.Length);
    }

    [Fact]
    public async Task Rejects_Items_From_Another_Project_And_Invalid_Jalali_Dates()
    {
        var firstProject = await CreateProjectAsync("ENG-002");
        var secondProject = await CreateProjectAsync("ENG-003");
        var productId = await CreateItemAsync(firstProject, "FG-001", "محصول", "FinishedProduct", "PCS");

        var crossProject = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{secondProject}/engineering/boms",
            new { productItemId = productId, version = "V1", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۰۹/۰۱" });
        Assert.Equal(HttpStatusCode.BadRequest, crossProject.StatusCode);

        var invalidDate = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{firstProject}/engineering/boms",
            new { productItemId = productId, version = "V2", outputQuantity = 1m, effectiveFromJalali = "۱۴۰۵/۱۳/۴۵" });
        Assert.Equal(HttpStatusCode.BadRequest, invalidDate.StatusCode);
    }

    private async Task<Guid> CreateProjectAsync(string code)
    {
        var response = await _client.PostAsJsonAsync("/api/umi-mom/projects", new {
            code, title = "پرونده مهندسی", currencyCode = "IRR", horizonPeriods = 2,
            discountRatePerPeriod = 0.1m, cvarConfidence = 0.95m, openingAvailableCash = 0m,
            assumptionsJson = "{}"
        });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    private async Task<Guid> CreateItemAsync(Guid projectId, string code, string name, string itemType, string unit)
    {
        var response = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/engineering/items",
            new { code, name, itemType, unitCode = unit, specification = "مشخصات فنی ثبت‌شده" });
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return json.RootElement.GetProperty("id").GetGuid();
    }

    private async Task RefreshCsrfAsync()
    {
        var response = await _client.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
        Assert.False(string.IsNullOrWhiteSpace(response?.RequestToken));
        _client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        _client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", response!.RequestToken);
    }

    private sealed record CsrfResponse(string RequestToken);
    private sealed record LoginRequest(string UserName, string Password, bool RememberMe);
}
