using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProjectTaskTenantTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateContext(string databaseName, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task ProjectTaskQueryFilter_IsolatesCompanies()
    {
        var database = Guid.NewGuid().ToString("N");

        await using (var companyOne = CreateContext(database, 1))
        {
            var project = new WorkProject { Name = "Company one project", OwnerId = "owner-1", DateStart = DateTime.UtcNow };
            companyOne.Projects.Add(project);
            await companyOne.SaveChangesAsync();
            companyOne.ProjectTasks.Add(new ProjectTask
            {
                ProjectId = project.Id, Title = "Company one task", AssigneeId = "user-1", Status = "برای انجام"
            });
            await companyOne.SaveChangesAsync();
        }

        await using (var companyTwo = CreateContext(database, 2))
        {
            var project = new WorkProject { Name = "Company two project", OwnerId = "owner-2", DateStart = DateTime.UtcNow };
            companyTwo.Projects.Add(project);
            await companyTwo.SaveChangesAsync();
            companyTwo.ProjectTasks.Add(new ProjectTask
            {
                ProjectId = project.Id, Title = "Company two task", AssigneeId = "user-2", Status = "برای انجام"
            });
            await companyTwo.SaveChangesAsync();
        }

        await using var selected = CreateContext(database, 1);
        var tasks = await selected.ProjectTasks.AsNoTracking().ToListAsync();

        var task = Assert.Single(tasks);
        Assert.Equal("Company one task", task.Title);
        Assert.Equal(1, task.CompanyId);
    }

    [Fact]
    public async Task ProjectTaskWrite_IsStampedWithActiveCompany()
    {
        await using var db = CreateContext(Guid.NewGuid().ToString("N"), 7);
        var project = new WorkProject { Name = "Scoped project", OwnerId = "owner", DateStart = DateTime.UtcNow };
        db.Projects.Add(project);
        await db.SaveChangesAsync();

        var task = new ProjectTask
        {
            CompanyId = 999, ProjectId = project.Id, Title = "Tenant-stamped task",
            AssigneeId = "employee", Status = "برای انجام"
        };
        db.ProjectTasks.Add(task);
        await db.SaveChangesAsync();

        Assert.Equal(7, task.CompanyId);
    }

    [Fact]
    public void ProjectTaskUpdate_FromAnotherCompany_IsRejected()
    {
        using var db = CreateContext(Guid.NewGuid().ToString("N"), 8);
        var foreign = new ProjectTask
        {
            Id = 45, CompanyId = 9, ProjectId = 12, Title = "Foreign task",
            AssigneeId = "foreign-user", Status = "برای انجام"
        };
        db.Attach(foreign);
        db.Entry(foreign).Property(x => x.Title).CurrentValue = "Tampered task";
        db.Entry(foreign).Property(x => x.Title).IsModified = true;

        Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
    }

    [Fact]
    public async Task MissingCompanyScope_HidesProjectTasks()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var tenant = CreateContext(database, 3))
        {
            var project = new WorkProject { Name = "Tenant three", OwnerId = "owner", DateStart = DateTime.UtcNow };
            tenant.Projects.Add(project);
            await tenant.SaveChangesAsync();
            tenant.ProjectTasks.Add(new ProjectTask
            {
                ProjectId = project.Id, Title = "Tenant three task", AssigneeId = "owner", Status = "برای انجام"
            });
            await tenant.SaveChangesAsync();
        }

        await using var noTenant = CreateContext(database, null);
        Assert.Empty(await noTenant.ProjectTasks.AsNoTracking().ToListAsync());
    }
}
