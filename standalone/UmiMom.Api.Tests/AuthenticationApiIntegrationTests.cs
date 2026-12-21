using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

[Collection("UMIMOM environment")]
public sealed class AuthenticationApiIntegrationTests : IAsyncLifetime
{
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), "umi-mom-auth-" + Guid.NewGuid().ToString("N"));
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", _dataDirectory);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER", "integration-admin");
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD", "Integration-Admin-Password-2026!");
        _factory = new WebApplicationFactory<Program>();
        _client = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        return Task.CompletedTask;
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
    public void PersistsDataProtectionKeysOutsideApplicationAcrossProviderRecreation()
    {
        var keyDirectory = Path.Combine(_dataDirectory, "dataprotection-keys");
        Assert.True(Directory.Exists(keyDirectory));
        var keyFiles = Directory.GetFiles(keyDirectory, "*.xml");
        Assert.NotEmpty(keyFiles);

        var firstProtector = _factory.Services
            .GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>()
            .CreateProtector("UMI-MOM.Tests.RestartPersistence");
        var protectedValue = firstProtector.Protect("survives-app-restart");

        var restartedServices = new ServiceCollection();
        var restartedDataProtection = restartedServices.AddDataProtection()
            .SetApplicationName("UMI-MOM")
            .PersistKeysToFileSystem(new DirectoryInfo(keyDirectory));
        if (OperatingSystem.IsWindows())
            restartedDataProtection.ProtectKeysWithDpapi(protectToLocalMachine: true);
        using var restartedProvider = restartedServices.BuildServiceProvider();
        var secondProtector = restartedProvider
            .GetRequiredService<Microsoft.AspNetCore.DataProtection.IDataProtectionProvider>()
            .CreateProtector("UMI-MOM.Tests.RestartPersistence");

        Assert.Equal("survives-app-restart", secondProtector.Unprotect(protectedValue));
    }

    [Fact]
    public async Task Enforces_Login_Roles_Csrf_And_Independent_Project_Financial_Evaluation()
    {
        var endpoints = _factory.Services.GetServices<EndpointDataSource>().SelectMany(x => x.Endpoints).OfType<RouteEndpoint>();
        Assert.DoesNotContain(endpoints, x => x.RoutePattern.RawText == "/api/auth/register");

        var health = await _client.GetAsync("/api/umi-mom/health");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
        var anonymousProjects = await _client.GetAsync("/api/umi-mom/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, anonymousProjects.StatusCode);

        await RefreshCsrfAsync(_client);
        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("integration-admin", "Integration-Admin-Password-2026!", true));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        await RefreshCsrfAsync(_client);
        var adminAudit = await _client.GetAsync("/api/auth/audit");
        Assert.Equal(HttpStatusCode.OK, adminAudit.StatusCode);
        Assert.Contains("auth.login", await adminAudit.Content.ReadAsStringAsync());
        await using (var auditScope = _factory.Services.CreateAsyncScope())
        {
            var auditDb = auditScope.ServiceProvider.GetRequiredService<UmiMomDbContext>();
            var auditEvent = await auditDb.SecurityAuditEvents.FirstAsync();
            auditEvent.EventType = "tampered";
            await Assert.ThrowsAsync<InvalidOperationException>(() => auditDb.SaveChangesAsync());
        }
        await RefreshCsrfAsync(_client);

        var createUser = await _client.PostAsJsonAsync("/api/auth/users",
            new CreateLocalUserRequest("integration-viewer", "viewer@example.local",
                "Integration-Viewer-Password-2026!", ["Viewer"]));
        Assert.Equal(HttpStatusCode.Created, createUser.StatusCode);

        var projectResponse = await _client.PostAsJsonAsync("/api/umi-mom/projects", new
        {
            code = "INTEG-FIN-001", title = "Integration financial case", currencyCode = "IRR",
            horizonPeriods = 3, discountRatePerPeriod = 0.1m, cvarConfidence = 0.95m,
            openingAvailableCash = 0m, assumptionsJson = "{}",
            financeRatePerPeriod = 0.1m, reinvestmentRatePerPeriod = 0.1m
        });
        Assert.Equal(HttpStatusCode.Created, projectResponse.StatusCode);
        using var projectJson = JsonDocument.Parse(await projectResponse.Content.ReadAsStringAsync());
        var projectId = projectJson.RootElement.GetProperty("id").GetGuid();

        var scenarioResponse = await _client.PostAsJsonAsync($"/api/umi-mom/projects/{projectId}/scenarios",
            new { code = "BASE", name = "Base", probability = 1m });
        Assert.Equal(HttpStatusCode.Created, scenarioResponse.StatusCode);
        using var scenarioJson = JsonDocument.Parse(await scenarioResponse.Content.ReadAsStringAsync());
        var scenarioId = scenarioJson.RootElement.GetProperty("id").GetGuid();

        var periods = new[]
        {
            new { periodNumber = 1, revenue = 0m, variableOperatingCost = 0m, fixedOperatingCost = 0m,
                capitalExpenditure = 100m, taxPaid = 0m, changeInWorkingCapital = 0m, otherNetCashFlow = 0m,
                debtDrawdown = 40m, interestExpense = 0m, principalRepayment = 0m, maintenanceCapitalExpenditure = 0m, salvageValue = (decimal?)null },
            new { periodNumber = 2, revenue = 60m, variableOperatingCost = 0m, fixedOperatingCost = 0m,
                capitalExpenditure = 0m, taxPaid = 0m, changeInWorkingCapital = 0m, otherNetCashFlow = 0m,
                debtDrawdown = 0m, interestExpense = 5m, principalRepayment = 10m, maintenanceCapitalExpenditure = 0m, salvageValue = (decimal?)null },
            new { periodNumber = 3, revenue = 60m, variableOperatingCost = 0m, fixedOperatingCost = 0m,
                capitalExpenditure = 0m, taxPaid = 0m, changeInWorkingCapital = 0m, otherNetCashFlow = 0m,
                debtDrawdown = 0m, interestExpense = 5m, principalRepayment = 10m, maintenanceCapitalExpenditure = 0m, salvageValue = (decimal?)null }
        };
        foreach (var period in periods)
        {
            var response = await _client.PostAsJsonAsync($"/api/umi-mom/scenarios/{scenarioId}/periods", period);
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        }

        using var evaluation = JsonDocument.Parse(await (await _client.GetAsync($"/api/umi-mom/projects/{projectId}/evaluation")).Content.ReadAsStringAsync());
        var root = evaluation.RootElement;
        Assert.True(root.GetProperty("isComplete").GetBoolean());
        Assert.Equal(4.132231m, root.GetProperty("expectedNpv").GetDecimal(), 5);
        var scenario = root.GetProperty("scenarios")[0];
        Assert.Equal(4m, scenario.GetProperty("minimumDscr").GetDecimal(), 5);
        Assert.True(scenario.GetProperty("financingMetricsComplete").GetBoolean());
        Assert.True(scenario.GetProperty("irr").ValueKind != JsonValueKind.Null);
        Assert.True(scenario.GetProperty("mirr").ValueKind != JsonValueKind.Null);
        Assert.True(scenario.GetProperty("equityIrr").ValueKind != JsonValueKind.Null);
        Assert.Equal(1.666667m, scenario.GetProperty("paybackPeriod").GetDecimal(), 5);
        Assert.Equal(1.916667m, scenario.GetProperty("discountedPaybackPeriod").GetDecimal(), 5);
        Assert.Equal(1.041322m, scenario.GetProperty("profitabilityIndex").GetDecimal(), 5);

        var connector = await _client.PostAsJsonAsync("/api/umi-mom/connectors", new ConnectorProfileCreateRequest(
            "integration-sql", "SQLSERVER", "localhost,1433", "SourceDb", "dbo", "UMIMOM_CONNECTOR_INTEGRATION",
            """[{"schema":"dbo","table":"Sales","keyColumn":"Id","columns":["Id","Qty"]}]"""));
        Assert.Equal(HttpStatusCode.Created, connector.StatusCode);

        using var viewer = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        await RefreshCsrfAsync(viewer);
        var viewerLogin = await viewer.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("integration-viewer", "Integration-Viewer-Password-2026!", true));
        Assert.Equal(HttpStatusCode.OK, viewerLogin.StatusCode);
        var viewerProjects = await viewer.GetAsync("/api/umi-mom/projects");
        Assert.Equal(HttpStatusCode.OK, viewerProjects.StatusCode);
        var connectorDenied = await viewer.GetAsync("/api/umi-mom/connectors");
        Assert.Equal(HttpStatusCode.Forbidden, connectorDenied.StatusCode);

        var logout = await _client.PostAsJsonAsync("/api/auth/logout", new { });
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        var afterLogout = await _client.GetAsync("/api/umi-mom/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
    }

    [Fact]
    public async Task PortalIntegratedMode_AllowsAnonymousCsrfBootstrap_AndKeepsProjectDataProtected()
    {
        var previousMode = Environment.GetEnvironmentVariable("UMIMOM_MODE");
        var previousDataDirectory = Environment.GetEnvironmentVariable("UMIMOM_DATA_DIR");
        var integratedDataDirectory = Path.Combine(_dataDirectory, "integrated-mode");
        try
        {
            Environment.SetEnvironmentVariable("UMIMOM_MODE", "PortalIntegrated");
            Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", integratedDataDirectory);
            using var integratedFactory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
            using var client = integratedFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
            client.DefaultRequestHeaders.Add("X-UMI-Data-Mode", "connected");

            var csrf = await client.GetAsync("/api/auth/csrf");
            Assert.Equal(HttpStatusCode.OK, csrf.StatusCode);
            var csrfPayload = await csrf.Content.ReadFromJsonAsync<CsrfResponse>();
            Assert.False(string.IsNullOrWhiteSpace(csrfPayload?.RequestToken));

            var anonymousProjects = await client.GetAsync("/api/umi-mom/projects");
            Assert.Equal(HttpStatusCode.Unauthorized, anonymousProjects.StatusCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("UMIMOM_MODE", previousMode);
            Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", previousDataDirectory);
        }
    }

    [Fact]
    public async Task PortalIntegratedMode_BindsCsrfToTrustedPortalIdentity_AndIsolatesTenantData()
    {
        var previousMode = Environment.GetEnvironmentVariable("UMIMOM_MODE");
        var previousDataDirectory = Environment.GetEnvironmentVariable("UMIMOM_DATA_DIR");
        var integratedDataDirectory = Path.Combine(_dataDirectory, "authenticated-integrated-mode");
        try
        {
            Environment.SetEnvironmentVariable("UMIMOM_MODE", "PortalIntegrated");
            Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", integratedDataDirectory);
            using var integratedFactory = new WebApplicationFactory<Program>()
                .WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
            using var tenantOne = integratedFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
            tenantOne.DefaultRequestHeaders.Add("X-UMI-Data-Mode", "connected");
            tenantOne.DefaultRequestHeaders.Add("X-Portal-UserId", "portal-csrf-user");
            tenantOne.DefaultRequestHeaders.Add("X-Portal-UserName", "Portal CSRF User");
            tenantOne.DefaultRequestHeaders.Add("X-Portal-CompanyId", "41");
            tenantOne.DefaultRequestHeaders.Add("X-Portal-Roles", "Admin,DataAdmin,Approver,Planner,Analyst,Viewer");

            var csrf = await tenantOne.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
            Assert.False(string.IsNullOrWhiteSpace(csrf?.RequestToken));
            tenantOne.DefaultRequestHeaders.Add("X-XSRF-TOKEN", csrf!.RequestToken);

            var created = await tenantOne.PostAsJsonAsync("/api/umi-mom/projects", new
            {
                code = "PORTAL-CSRF-001", title = "Portal authenticated CSRF test", currencyCode = "IRR",
                horizonPeriods = 12, discountRatePerPeriod = 0.02m, cvarConfidence = 0.95m,
                openingAvailableCash = 0m, assumptionsJson = "{}",
                financeRatePerPeriod = 0.01m, reinvestmentRatePerPeriod = 0.01m, taxRate = 0m
            });
            Assert.Equal(HttpStatusCode.Created, created.StatusCode);
            using var createdJson = JsonDocument.Parse(await created.Content.ReadAsStringAsync());
            var projectId = createdJson.RootElement.GetProperty("id").GetGuid();

            using var tenantTwo = integratedFactory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
            tenantTwo.DefaultRequestHeaders.Add("X-UMI-Data-Mode", "connected");
            tenantTwo.DefaultRequestHeaders.Add("X-Portal-UserId", "portal-csrf-user");
            tenantTwo.DefaultRequestHeaders.Add("X-Portal-UserName", "Portal CSRF User");
            tenantTwo.DefaultRequestHeaders.Add("X-Portal-CompanyId", "42");
            tenantTwo.DefaultRequestHeaders.Add("X-Portal-Roles", "Admin,DataAdmin,Approver,Planner,Analyst,Viewer");
            var otherCompanyProjects = await tenantTwo.GetAsync("/api/umi-mom/projects");
            Assert.Equal(HttpStatusCode.OK, otherCompanyProjects.StatusCode);
            Assert.Equal("[]", await otherCompanyProjects.Content.ReadAsStringAsync());
            var crossTenant = await tenantTwo.GetAsync($"/api/umi-mom/projects/{projectId}/scenarios");
            Assert.Equal(HttpStatusCode.NotFound, crossTenant.StatusCode);
        }
        finally
        {
            Environment.SetEnvironmentVariable("UMIMOM_MODE", previousMode);
            Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", previousDataDirectory);
        }
    }
    private static async Task RefreshCsrfAsync(HttpClient client)
    {
        var response = await client.GetFromJsonAsync<CsrfResponse>("/api/auth/csrf");
        Assert.False(string.IsNullOrWhiteSpace(response?.RequestToken));
        client.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        client.DefaultRequestHeaders.Add("X-XSRF-TOKEN", response!.RequestToken);
    }

    private sealed record CsrfResponse(string RequestToken);
}
