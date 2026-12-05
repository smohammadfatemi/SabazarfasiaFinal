using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class TenantWriteBoundaryTests
{
    private sealed class FixedCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId => companyId;
    }

    private static PortalDbContext CreateContext(int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString("N"))
            .Options;
        return new PortalDbContext(options, new FixedCompanyScope(companyId));
    }

    [Fact]
    public void SaveChanges_BoolOverload_RejectsTenantWriteWithoutCompany()
    {
        using var db = CreateContext(null);
        db.Projects.Add(new WorkProject { Name = "نباید ذخیره شود" });

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges(acceptAllChangesOnSuccess: false));
    }

    [Fact]
    public async Task SaveChangesAsync_BoolOverload_RejectsTenantWriteWithoutCompany()
    {
        await using var db = CreateContext(null);
        db.Projects.Add(new WorkProject { Name = "نباید ذخیره شود" });

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => db.SaveChangesAsync(acceptAllChangesOnSuccess: false, CancellationToken.None));
    }

    [Fact]
    public void SaveChanges_WithValidatedCompany_AssignsServerOwnedCompanyId()
    {
        using var db = CreateContext(42);
        var project = new WorkProject { CompanyId = 7, Name = "پروژه آزمایشی" };

        db.Projects.Add(project);
        db.SaveChanges();

        Assert.Equal(42, project.CompanyId);
    }
    [Fact]
    public void SaveChanges_RejectsDetachedUpdateFromAnotherCompany()
    {
        using var db = CreateContext(42);
        var foreignProject = new WorkProject { Id = 15, CompanyId = 7, Name = "رکورد شرکت دیگر" };

        db.Attach(foreignProject);
        db.Entry(foreignProject).State = EntityState.Modified;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public void SaveChanges_RejectsDetachedDeleteFromAnotherCompany()
    {
        using var db = CreateContext(42);
        var foreignProject = new WorkProject { Id = 15, CompanyId = 7, Name = "رکورد شرکت دیگر" };

        db.Attach(foreignProject);
        db.Entry(foreignProject).State = EntityState.Deleted;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

}
