using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProjectRelationshipTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    [Fact]
    public void ProjectTaskRelationship_UsesCompositeTenantForeignKey()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(ProjectTask))!;
        var relationship = Assert.Single(entity.GetForeignKeys(), x => x.PrincipalEntityType.ClrType == typeof(WorkProject));

        Assert.Equal(new[] { nameof(ProjectTask.CompanyId), nameof(ProjectTask.ProjectId) }, relationship.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(WorkProject.CompanyId), nameof(WorkProject.Id) }, relationship.PrincipalKey.Properties.Select(x => x.Name));
    }

    [Fact]
    public void ProjectMemberRelationship_UsesCompositeTenantForeignKey()
    {
        using var db = CreateContext();
        var entity = db.Model.FindEntityType(typeof(ProjectMember))!;
        var relationship = Assert.Single(entity.GetForeignKeys(), x => x.PrincipalEntityType.ClrType == typeof(WorkProject));

        Assert.Equal(new[] { nameof(ProjectMember.CompanyId), nameof(ProjectMember.ProjectId) }, relationship.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(WorkProject.CompanyId), nameof(WorkProject.Id) }, relationship.PrincipalKey.Properties.Select(x => x.Name));
    }

    private static PortalDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(1));
    }
}
