using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;

[CollectionDefinition("UMIMOM environment", DisableParallelization = true)]
public sealed class UmiMomEnvironmentCollection { }

[Collection("UMIMOM environment")]
public sealed class IntegratedIndependentModeTests : IAsyncLifetime
{
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), "umi-mom-dual-mode-" + Guid.NewGuid().ToString("N"));
    private readonly string? _previousMode = Environment.GetEnvironmentVariable("UMIMOM_MODE");
    private readonly string? _previousData = Environment.GetEnvironmentVariable("UMIMOM_DATA_DIR");
    private readonly string? _previousUser = Environment.GetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER");
    private readonly string? _previousPassword = Environment.GetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD");
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _independent = null!;

    public Task InitializeAsync()
    {
        Environment.SetEnvironmentVariable("UMIMOM_MODE", "PortalIntegrated");
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", _dataDirectory);
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_USER", "dual-mode-admin");
        Environment.SetEnvironmentVariable("UMIMOM_BOOTSTRAP_ADMIN_PASSWORD", "Dual-Mode-Admin-Password-2026!");
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder => builder.UseEnvironment("Testing"));
        _independent = _factory.CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        _independent.DefaultRequestHeaders.Add("X-UMI-Data-Mode", "independent");
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _independent.Dispose();
        _factory.Dispose();
        Environment.SetEnvironmentVariable("UMIMOM_MODE", _previousMode);
        Environment.SetEnvironmentVariable("UMIMOM_DATA_DIR", _previousData);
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
    public async Task Independent_Mode_Uses_Local_Identity_And_Database_While_Connected_Mode_Uses_Portal_Tenant()
    {
        var independentHealth = await _independent.GetFromJsonAsync<JsonElement>("/api/umi-mom/health");
        Assert.Equal("independent", independentHealth.GetProperty("dataMode").GetString());
        Assert.Equal("standalone-sqlite", independentHealth.GetProperty("storageMode").GetString());

        var csrf = await _independent.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        _independent.DefaultRequestHeaders.Add("X-XSRF-TOKEN", csrf.GetProperty("requestToken").GetString());
        var login = await _independent.PostAsJsonAsync("/api/auth/login",
            new LoginRequest("dual-mode-admin", "Dual-Mode-Admin-Password-2026!", true));
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        _independent.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");
        var refreshedCsrf = await _independent.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        _independent.DefaultRequestHeaders.Add("X-XSRF-TOKEN", refreshedCsrf.GetProperty("requestToken").GetString());

        var localIdentity = await _independent.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("local", localIdentity.GetProperty("authMode").GetString());

        var createProject = await _independent.PostAsJsonAsync("/api/umi-mom/projects", new
        {
            code = "INDEPENDENT-001",
            title = "Independent product data",
            currencyCode = "IRR",
            horizonPeriods = 3,
            discountRatePerPeriod = 0.1m,
            cvarConfidence = 0.95m,
            openingAvailableCash = 0m,
            assumptionsJson = "{}"
        });
        Assert.Equal(HttpStatusCode.Created, createProject.StatusCode);
        _independent.DefaultRequestHeaders.Remove("X-XSRF-TOKEN");

        using var unauthenticatedConnected = _factory.CreateClient();
        unauthenticatedConnected.DefaultRequestHeaders.Add("X-UMI-Data-Mode", "connected");
        var blockedConnectedRequest = await unauthenticatedConnected.GetAsync("/api/umi-mom/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, blockedConnectedRequest.StatusCode);

        using var connected = _factory.CreateClient();
        connected.DefaultRequestHeaders.Add("X-UMI-Data-Mode", "connected");
        connected.DefaultRequestHeaders.Add("X-Portal-UserId", "portal-user-7");
        connected.DefaultRequestHeaders.Add("X-Portal-UserName", "portal-admin");
        connected.DefaultRequestHeaders.Add("X-Portal-CompanyId", "7");
        connected.DefaultRequestHeaders.Add("X-Portal-Roles", "Admin");

        var connectedHealth = await connected.GetFromJsonAsync<JsonElement>("/api/umi-mom/health");
        Assert.Equal("connected", connectedHealth.GetProperty("dataMode").GetString());
        Assert.Equal("portal-company-connected-sqlite", connectedHealth.GetProperty("storageMode").GetString());

        var portalIdentity = await connected.GetFromJsonAsync<JsonElement>("/api/auth/me");
        Assert.Equal("portal", portalIdentity.GetProperty("authMode").GetString());
        Assert.Equal("7", portalIdentity.GetProperty("companyId").GetString());

        var connectedProjects = await connected.GetFromJsonAsync<JsonElement[]>("/api/umi-mom/projects");
        Assert.Empty(connectedProjects);
        var independentProjectsAfterSwitch = await _independent.GetFromJsonAsync<JsonElement[]>("/api/umi-mom/projects");
        Assert.Single(independentProjectsAfterSwitch);

        Assert.True(File.Exists(Path.Combine(_dataDirectory, "umi-mom.db")));
        Assert.True(File.Exists(Path.Combine(_dataDirectory, "tenants", "company-7", "connected.db")));
    }
}
