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

    private static PortalDbContext CreateContext(int? companyId, string? databaseName = null)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(databaseName ?? Guid.NewGuid().ToString("N"))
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
    public void Projects_QueryFilter_ReturnsOnlyActiveCompanyRecords()
    {
        var databaseName = Guid.NewGuid().ToString("N");

        using (var companyA = CreateContext(42, databaseName))
        {
            companyA.Projects.Add(new WorkProject { Name = "پروژه شرکت الف" });
            companyA.SaveChanges();
        }

        using (var companyB = CreateContext(7, databaseName))
        {
            companyB.Projects.Add(new WorkProject { Name = "پروژه شرکت ب" });
            companyB.SaveChanges();
        }

        using var reader = CreateContext(42, databaseName);
        var visibleProjects = reader.Projects.AsNoTracking().ToList();

        var visibleProject = Assert.Single(visibleProjects);
        Assert.Equal("پروژه شرکت الف", visibleProject.Name);
        Assert.Equal(42, visibleProject.CompanyId);
    }

    [Fact]
    public void Projects_QueryFilter_HidesAllRecordsWithoutActiveCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");

        using (var seeded = CreateContext(42, databaseName))
        {
            seeded.Projects.Add(new WorkProject { Name = "پروژه محرمانه شرکت" });
            seeded.SaveChanges();
        }

        using var readerWithoutCompany = CreateContext(null, databaseName);
        Assert.Empty(readerWithoutCompany.Projects.AsNoTracking().ToList());
    }

    [Fact]
    public void CompanyMemberships_QueryFilter_ReturnsOnlyActiveCompanyMemberships()
    {
        var databaseName = Guid.NewGuid().ToString("N");

        using (var companyA = CreateContext(42, databaseName))
        {
            companyA.CompanyMemberships.Add(new UserCompanyMembership { UserId = "user-a", Role = "Employee" });
            companyA.SaveChanges();
        }

        using (var companyB = CreateContext(7, databaseName))
        {
            companyB.CompanyMemberships.Add(new UserCompanyMembership { UserId = "user-b", Role = "Employee" });
            companyB.SaveChanges();
        }

        using var reader = CreateContext(42, databaseName);
        var visibleMemberships = reader.CompanyMemberships.AsNoTracking().ToList();

        var visibleMembership = Assert.Single(visibleMemberships);
        Assert.Equal("user-a", visibleMembership.UserId);
        Assert.Equal(42, visibleMembership.CompanyId);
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


    [Fact]
    public void SaveChanges_ModifiedEntity_CannotMoveRecordToAnotherCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        int projectId;

        using (var seed = CreateContext(42, databaseName))
        {
            var project = new WorkProject { Name = "رکورد متعلق به شرکت ۴۲" };
            seed.Projects.Add(project);
            seed.SaveChanges();
            projectId = project.Id;
        }

        using (var editor = CreateContext(42, databaseName))
        {
            var project = editor.Projects.Single(x => x.Id == projectId);
            project.CompanyId = 99;
            project.Name = "تلاش برای انتقال مالکیت";
            Assert.Throws<InvalidOperationException>(() => editor.SaveChanges());
        }

        using var verifier = CreateContext(42, databaseName);
        var saved = Assert.Single(verifier.Projects);
        Assert.Equal(42, saved.CompanyId);
        Assert.Equal("رکورد متعلق به شرکت ۴۲", saved.Name);
    }

    [Fact]
    public void SaveChanges_RejectsWritesForEveryTenantOwnedEntityWithoutCompany()
    {
        using var modelContext = CreateContext(42);
        var tenantTypes = modelContext.Model.GetEntityTypes()
            .Where(entityType => entityType.FindProperty("CompanyId") is not null)
            .Select(entityType => entityType.ClrType)
            .ToArray();

        foreach (var tenantType in tenantTypes)
        {
            using var db = CreateContext(null);
            var entity = Activator.CreateInstance(tenantType);
            Assert.NotNull(entity);
            db.Add(entity!);

            var exception = Assert.Throws<InvalidOperationException>(() => db.SaveChanges());
            Assert.Contains("no validated active company", exception.Message);
        }
    }

    [Fact]
    public void TenantOwnedEntities_AllHaveFailClosedQueryFilters()
    {
        using var db = CreateContext(42);
        var tenantTypes = db.Model.GetEntityTypes()
            .Where(entityType => entityType.FindProperty("CompanyId") is not null)
            .Select(entityType => entityType.ClrType)
            .ToArray();

        foreach (var type in tenantTypes)
        {
            var entityType = db.Model.FindEntityType(type);
            Assert.NotNull(entityType);
            var queryFilter = entityType!.GetQueryFilter();
            Assert.NotNull(queryFilter);
            Assert.Contains("CurrentCompanyId", queryFilter!.Body.ToString());
            Assert.Contains("CompanyId", queryFilter.Body.ToString());
        }
    }

    [Fact]
    public void TenantOwnedCompanyIdProperties_AreConcurrencyTokens()
    {
        using var db = CreateContext(42);
        var tenantTypes = db.Model.GetEntityTypes()
            .Where(entityType => entityType.FindProperty("CompanyId") is not null)
            .Select(entityType => entityType.ClrType)
            .ToArray();

        foreach (var type in tenantTypes)
        {
            var property = db.Model.FindEntityType(type)?.FindProperty("CompanyId");
            Assert.NotNull(property);
            Assert.True(property!.IsConcurrencyToken, $"{type.Name}.CompanyId must be a concurrency token.");
        }
    }

    [Fact]
    public async Task SaveChangesAsync_ModifiedEntity_CannotMoveRecordToAnotherCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        int projectId;

        await using (var seed = CreateContext(42, databaseName))
        {
            var project = new WorkProject { Name = "رکورد متعلق به شرکت ۴۲" };
            seed.Projects.Add(project);
            await seed.SaveChangesAsync();
            projectId = project.Id;
        }

        await using (var editor = CreateContext(42, databaseName))
        {
            var project = await editor.Projects.SingleAsync(x => x.Id == projectId);
            project.CompanyId = 99;
            project.Name = "تلاش غیرهمزمان برای انتقال مالکیت";
            await Assert.ThrowsAsync<InvalidOperationException>(() => editor.SaveChangesAsync());
        }

        await using var verifier = CreateContext(42, databaseName);
        var saved = Assert.Single(await verifier.Projects.ToListAsync());
        Assert.Equal(42, saved.CompanyId);
        Assert.Equal("رکورد متعلق به شرکت ۴۲", saved.Name);
    }
    [Fact]
    public async Task SaveChangesAsync_RejectsWritesForEveryTenantOwnedEntityWithoutCompany()
    {
        await using var modelContext = CreateContext(42);
        var tenantTypes = modelContext.Model.GetEntityTypes()
            .Where(entityType => entityType.FindProperty("CompanyId") is not null)
            .Select(entityType => entityType.ClrType)
            .ToArray();

        foreach (var tenantType in tenantTypes)
        {
            await using var db = CreateContext(null);
            var entity = Activator.CreateInstance(tenantType);
            Assert.NotNull(entity);
            db.Add(entity!);

            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => db.SaveChangesAsync());
            Assert.Contains("no validated active company", exception.Message);
        }
    }


    [Fact]
    public async Task SaveChangesAsync_RejectsDetachedUpdateAndDeleteFromAnotherCompany()
    {
        await using (var updateDb = CreateContext(42))
        {
            var foreignProject = new WorkProject { Id = 15, CompanyId = 7, Name = "رکورد شرکت دیگر" };
            updateDb.Attach(foreignProject);
            updateDb.Entry(foreignProject).State = EntityState.Modified;

            await Assert.ThrowsAsync<InvalidOperationException>(() => updateDb.SaveChangesAsync());
        }

        await using (var deleteDb = CreateContext(42))
        {
            var foreignProject = new WorkProject { Id = 16, CompanyId = 7, Name = "رکورد شرکت دیگر" };
            deleteDb.Attach(foreignProject);
            deleteDb.Entry(foreignProject).State = EntityState.Deleted;

            await Assert.ThrowsAsync<InvalidOperationException>(() => deleteDb.SaveChangesAsync());
        }
    }


    [Fact]
    public void SaveChanges_ModifiedNonKeyTenantEntity_CannotMoveRecordToAnotherCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        int notificationId;

        using (var seed = CreateContext(42, databaseName))
        {
            var notification = new PortalNotification
            {
                UserId = "user-42",
                Title = "اعلان اصلی",
                Message = "متن اصلی"
            };
            seed.Notifications.Add(notification);
            seed.SaveChanges();
            notificationId = notification.Id;
        }

        using (var editor = CreateContext(42, databaseName))
        {
            var notification = editor.Notifications.Single(x => x.Id == notificationId);
            notification.CompanyId = 99;
            notification.Title = "ویرایش مجاز";
            editor.SaveChanges();
        }

        using var verifier = CreateContext(42, databaseName);
        var saved = Assert.Single(verifier.Notifications);
        Assert.Equal(42, saved.CompanyId);
        Assert.Equal("ویرایش مجاز", saved.Title);
        Assert.Equal("متن اصلی", saved.Message);
    }


    [Fact]
    public async Task SaveChangesAsync_ModifiedNonKeyTenantEntity_CannotMoveRecordToAnotherCompany()
    {
        var databaseName = Guid.NewGuid().ToString("N");
        int notificationId;

        await using (var seed = CreateContext(42, databaseName))
        {
            var notification = new PortalNotification
            {
                UserId = "user-42",
                Title = "اعلان اصلی",
                Message = "متن اصلی"
            };
            seed.Notifications.Add(notification);
            await seed.SaveChangesAsync();
            notificationId = notification.Id;
        }

        await using (var editor = CreateContext(42, databaseName))
        {
            var notification = await editor.Notifications.SingleAsync(x => x.Id == notificationId);
            notification.CompanyId = 99;
            notification.Title = "ویرایش مجاز غیرهمزمان";
            await editor.SaveChangesAsync();
        }

        await using var verifier = CreateContext(42, databaseName);
        var saved = Assert.Single(await verifier.Notifications.ToListAsync());
        Assert.Equal(42, saved.CompanyId);
        Assert.Equal("ویرایش مجاز غیرهمزمان", saved.Title);
        Assert.Equal("متن اصلی", saved.Message);
    }

}
