using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class PortalIntelligenceServiceIntegrationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static string ConnectionString =>
        Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
        ?? throw new InvalidOperationException("ConnectionStrings__Portal must point to the isolated SQL Server IntegrationQA database.");

    private static ClaimsPrincipal TestUser() =>
        new(new ClaimsIdentity(new[] { new Claim(ClaimTypes.NameIdentifier, "portal-intelligence-test-user") }, "IntegrationTest"));

    private static IReadOnlySet<string> AllowedMenus => new HashSet<string>(new[]
    {
        "Dashboard", "Reports", "Finance", "CRM", "CrmAdmin", "Quotations", "QuotationTemplates",
        "Sales", "Procurement", "Warehouse", "Manufacturing", "Maintenance", "Equipment", "Projects",
        "Roadmap", "Technician", "Requests", "Personnel", "Payroll", "PersonnelIntegration",
        "Forms", "Documents", "Correspondence", "Communications", "Suggestions", "Notes",
        "Notifications", "Messages", "KnowledgeBase", "Integrations", "Memberships", "UserGroups",
        "RolePermissions", "Branding", "Updates", "Activity", "Profile", "PhoneDirectory",
        "CustomerOrder", "Feasibility", "UMIMOM"
    }, StringComparer.Ordinal);

    [Fact]
    public async Task ModuleInsightQueries_TranslateAndExecuteOnSqlServer()
    {
        var scope = new TestCompanyScope(999999);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using var db = new PortalDbContext(options, scope);
        var service = new PortalIntelligenceService(db, scope);

        foreach (var module in new[]
        {
            "finance", "crm", "crmadmin", "quotations", "quotationtemplates",
            "sales", "procurement", "warehouse", "manufacturing", "maintenance",
            "roadmap", "projects", "service", "technician", "requests", "personnel",
            "payroll", "personnelintegration", "documents", "forms", "correspondence",
            "communications", "suggestions", "reminders", "messages", "notifications",
            "knowledge", "governance", "integrations", "memberships", "usergroups",
            "rolepermissions", "branding", "activity", "updates", "profile", "directory"
        })
        {
            var insights = await service.GetAsync(module, TestUser(), AllowedMenus);
            Assert.NotNull(insights);
        }
    }

    [Fact]
    public async Task DashboardInsightAggregation_ExecutesOnSqlServer()
    {
        var scope = new TestCompanyScope(999999);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using var db = new PortalDbContext(options, scope);
        var service = new PortalIntelligenceService(db, scope);

        var insights = await service.GetAsync("dashboard", TestUser(), AllowedMenus);

        Assert.NotNull(insights);
        Assert.True(insights.Count <= 12);
    }

    [Fact]
    public async Task MissingCompanyScope_ReturnsNoTenantData()
    {
        var scope = new TestCompanyScope(null);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using var db = new PortalDbContext(options, scope);
        var service = new PortalIntelligenceService(db, scope);

        var insights = await service.GetAsync("finance", TestUser(), AllowedMenus);

        Assert.Empty(insights);
    }

    [Fact]
    public async Task ModuleWithoutPermission_ReturnsNoModuleData()
    {
        var scope = new TestCompanyScope(999999);
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;

        await using var db = new PortalDbContext(options, scope);
        var service = new PortalIntelligenceService(db, scope);

        var insights = await service.GetAsync("finance", TestUser(), new HashSet<string>(StringComparer.Ordinal));

        Assert.Empty(insights);
    }
}
