using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MaintenanceTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string database, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(database).Options, new Scope(companyId));

    [Fact]
    public async Task MaintenanceRecords_AreStampedAndIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        int assetId;
        await using (var companyA = Context(database, 101))
        {
            var asset = new MaintenanceAsset
            {
                CompanyId = 999, AssetCode = "PRESS-01", Name = "پرس شماره یک",
                Criticality = MaintenanceAssetCriticality.Critical,
                Strategy = MaintenanceStrategy.Preventive,
                RatedCapacity = 25m, CapacityUnit = "تن"
            };
            companyA.MaintenanceAssets.Add(asset);
            await companyA.SaveChangesAsync();
            assetId = asset.Id;

            companyA.MaintenancePlans.Add(new MaintenancePlan
            {
                CompanyId = 999, AssetId = asset.Id, Title = "بازرسی ماهانه",
                IntervalDays = 30, LastPerformedAtUtc = DateTime.UtcNow.Date,
                NextDueAtUtc = DateTime.UtcNow.Date.AddDays(30),
                Checklist = "بازرسی ایمنی و روانکاری", RequiredSkill = "تعمیرکار مکانیک",
                RequiredTools = "گریس‌پمپ", SafetyRequirements = "قفل و برچسب‌گذاری",
                CreatedByUserId = "user-a"
            });
            await companyA.SaveChangesAsync();
        }

        await using (var companyB = Context(database, 202))
        {
            Assert.Empty(await companyB.MaintenanceAssets.ToListAsync());
            Assert.Empty(await companyB.MaintenancePlans.ToListAsync());
            companyB.MaintenanceAssets.Add(new MaintenanceAsset
            {
                AssetCode = "MOTOR-01", Name = "موتور شرکت ب",
                CreatedByUserId = "user-b"
            });
            await companyB.SaveChangesAsync();
        }

        await using var selected = Context(database, 101);
        var storedAsset = Assert.Single(await selected.MaintenanceAssets.ToListAsync());
        Assert.Equal(assetId, storedAsset.Id);
        Assert.Equal(101, storedAsset.CompanyId);
        var plan = Assert.Single(await selected.MaintenancePlans.ToListAsync());
        Assert.Equal(101, plan.CompanyId);
        Assert.Equal("قفل و برچسب‌گذاری", plan.SafetyRequirements);
    }

    [Fact]
    public async Task MaintenanceWrites_RequireAValidatedCompany()
    {
        await using var db = Context(Guid.NewGuid().ToString("N"), null);
        db.MaintenanceAssets.Add(new MaintenanceAsset
        {
            AssetCode = "NO-TENANT", Name = "نباید ثبت شود",
            CreatedByUserId = "user"
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public void AssetParentRelationship_IsCompanyScoped()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 1);
        var fk = db.Model.FindEntityType(typeof(MaintenanceAsset))!.GetForeignKeys()
            .Single(x => x.Properties.Any(p => p.Name == nameof(MaintenanceAsset.ParentAssetId)));
        Assert.Contains(fk.Properties, x => x.Name == nameof(MaintenanceAsset.CompanyId));
        Assert.Equal(new[] { nameof(MaintenanceAsset.CompanyId), nameof(MaintenanceAsset.Id) },
            fk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public async Task MaintenanceKpiDefinitions_AreStampedAndIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = Context(database, 101))
        {
            companyA.MaintenanceKpiDefinitions.Add(new MaintenanceKpiDefinition
            {
                CompanyId = 999, Code = "MTBF", Name = "میانگین زمان بین خرابی",
                Formula = "فرمول مصوب شرکت", Unit = "ساعت", CalculationBoundary = "تجهیزات بحرانی خط ۱",
                DataSource = "شمارنده کارکرد و دستورکار", Frequency = "ماهانه",
                OwnerUserId = "owner-a", TargetValue = 100m, WarningThreshold = 80m,
                CreatedByUserId = "admin-a"
            });
            await companyA.SaveChangesAsync();
        }

        await using (var companyB = Context(database, 202))
        {
            Assert.Empty(await companyB.MaintenanceKpiDefinitions.ToListAsync());
            companyB.MaintenanceKpiDefinitions.Add(new MaintenanceKpiDefinition
            {
                Code = "MTTR", Name = "میانگین زمان تعمیر", Formula = "فرمول مصوب",
                Unit = "دقیقه", CalculationBoundary = "تجهیزات بحرانی", DataSource = "دستورکار",
                Frequency = "ماهانه", OwnerUserId = "owner-b", CreatedByUserId = "admin-b"
            });
            await companyB.SaveChangesAsync();
        }

        await using var selected = Context(database, 101);
        var kpi = Assert.Single(await selected.MaintenanceKpiDefinitions.ToListAsync());
        Assert.Equal(101, kpi.CompanyId);
        Assert.Equal("MTBF", kpi.Code);
        Assert.False(kpi.IsApproved);
    }

    [Theory]
    [InlineData("maker", "owner", "approver", true, true)]
    [InlineData("maker", "owner", "maker", true, false)]
    [InlineData("maker", "owner", "owner", true, false)]
    [InlineData("maker", "owner", "approver", false, false)]
    public void MaintenanceKpiApproval_RequiresIndependentAuthorizedApprover(
        string creator, string owner, string approver, bool hasRole, bool expected)
    {
        Assert.Equal(expected, MaintenanceKpiApprovalRules.CanApprove(creator, owner, approver, hasRole));
    }

    [Fact]
    public async Task MaintenanceKpiWrites_RequireAValidatedCompany()
    {
        await using var db = Context(Guid.NewGuid().ToString("N"), null);
        db.MaintenanceKpiDefinitions.Add(new MaintenanceKpiDefinition
        {
            Code = "OEE", Name = "اثربخشی کلی تجهیزات", Formula = "فرمول مصوب",
            Unit = "درصد", CalculationBoundary = "خط تولید", DataSource = "MES",
            Frequency = "روزانه", OwnerUserId = "owner", CreatedByUserId = "user"
        });
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }
    [Fact]
    public async Task MaintenanceAssigneeOptions_IncludeOnlyActiveMembersOfCurrentCompany()
    {
        await using var db = Context(Guid.NewGuid().ToString("N"), 101);
        db.Users.AddRange(
            new PortalUser { Id = "active-a", UserName = "active.a", DisplayName = "Active A" },
            new PortalUser { Id = "inactive-a", UserName = "inactive.a", DisplayName = "Inactive A" },
            new PortalUser { Id = "active-b", UserName = "active.b", DisplayName = "Active B" });
        db.CompanyMemberships.AddRange(
            new UserCompanyMembership { CompanyId = 101, UserId = "active-a", IsActive = true },
            new UserCompanyMembership { CompanyId = 101, UserId = "inactive-a", IsActive = false },
            new UserCompanyMembership { CompanyId = 202, UserId = "active-b", IsActive = true });
        await db.SaveChangesAsync();

        var options = await (from m in db.CompanyMemberships.AsNoTracking()
                             join u in db.Users.AsNoTracking() on m.UserId equals u.Id
                             where m.CompanyId == 101 && m.IsActive
                             orderby u.DisplayName, u.UserName
                             select new { u.Id, u.DisplayName, u.UserName }).ToListAsync();

        var selected = Assert.Single(options);
        Assert.Equal("active-a", selected.Id);
        Assert.Equal("Active A", selected.DisplayName);
    }
}
