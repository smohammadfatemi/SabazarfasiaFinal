using Microsoft.EntityFrameworkCore;
using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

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
    public async Task Enforces_Login_Roles_Csrf_Logout_And_No_Public_Registration()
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
        var auditJson = await adminAudit.Content.ReadAsStringAsync();
        Assert.Contains("auth.login", auditJson);
        await using (var auditScope = _factory.Services.CreateAsyncScope())
        {
            var auditDb = auditScope.ServiceProvider.GetRequiredService<UmiMomDbContext>();
            var auditEvent = await auditDb.SecurityAuditEvents.FirstAsync();
            auditEvent.EventType = "tampered";
            await Assert.ThrowsAsync<InvalidOperationException>(() => auditDb.SaveChangesAsync());
        }

        var createUser = await _client.PostAsJsonAsync("/api/auth/users",
            new CreateLocalUserRequest("integration-viewer", "viewer@example.local",
                "Integration-Viewer-Password-2026!", ["Viewer"]));
        Assert.Equal(HttpStatusCode.Created, createUser.StatusCode);

        var allowlist = """[{"schema":"dbo","table":"Sales","keyColumn":"Id","columns":["Id","Qty"]}]""";
        var connector = await _client.PostAsJsonAsync("/api/umi-mom/connectors",
            new ConnectorProfileCreateRequest("integration-sql", "SQLSERVER", "localhost,1433",
                "SourceDb", "dbo", "UMIMOM_CONNECTOR_INTEGRATION", allowlist));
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
        var viewerAudit = await viewer.GetAsync("/api/auth/audit");
        Assert.Equal(HttpStatusCode.Forbidden, viewerAudit.StatusCode);

        var logout = await _client.PostAsJsonAsync("/api/auth/logout", new { });
        Assert.Equal(HttpStatusCode.OK, logout.StatusCode);
        var afterLogout = await _client.GetAsync("/api/umi-mom/projects");
        Assert.Equal(HttpStatusCode.Unauthorized, afterLogout.StatusCode);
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
