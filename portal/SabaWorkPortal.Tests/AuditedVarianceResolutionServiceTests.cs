using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class AuditedVarianceResolutionServiceTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext CreateDb(string name, int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(name)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    [Fact]
    public async Task ResolutionIsPersistedAndCanBeReopened()
    {
        var database = Guid.NewGuid().ToString("N");
        await using var db = CreateDb(database, 7);
        var service = new AuditedVarianceResolutionService(db);
        var resolved = await service.SetAsync(7, 1404, "netProfit", true,
            "سند اصلاحی ثبت شد", "REF-1404-22", "finance.user");
        Assert.Equal("Resolved", resolved.Status);
        var latest = await service.GetLatestForYearAsync(7, 1404);
        Assert.True(latest.TryGetValue("netProfit", out var current));
        Assert.Equal("Resolved", current!.Status);
        Assert.Equal("REF-1404-22", current.Reference);
        Assert.Equal("سند اصلاحی ثبت شد", current.Note);

        var reopened = await service.SetAsync(7, 1404, "netProfit", false,
            "نیازمند بازبینی مجدد", "REF-1404-22", "finance.manager");
        Assert.Equal("Open", reopened.Status);
        latest = await service.GetLatestForYearAsync(7, 1404);
        Assert.Equal("Open", latest["netProfit"].Status);
        Assert.Equal(2, await db.FinanceAuditEvents.CountAsync());
    }

    [Fact]
    public async Task ResolutionRequiresSupportingNoteAndReference()
    {
        await using var db = CreateDb(Guid.NewGuid().ToString("N"), 7);
        var service = new AuditedVarianceResolutionService(db);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SetAsync(7, 1404, "totalAssets", true, "", "", "finance.user"));
        Assert.Empty(await db.FinanceAuditEvents.ToListAsync());
    }

    [Fact]
    public async Task ResolutionEventsAreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyOne = CreateDb(database, 1))
        {
            var service = new AuditedVarianceResolutionService(companyOne);
            await service.SetAsync(1, 1404, "netSales", true, "اصلاح شد", "DOC-1", "user-1");
        }
        await using var companyTwo = CreateDb(database, 2);
        var companyTwoService = new AuditedVarianceResolutionService(companyTwo);
        var rows = await companyTwoService.GetLatestForYearAsync(2, 1404);
        Assert.Empty(rows);
    }

    [Fact]
    public async Task UnknownFigureKeyIsRejected()
    {
        await using var db = CreateDb(Guid.NewGuid().ToString("N"), 7);
        var service = new AuditedVarianceResolutionService(db);
        await Assert.ThrowsAsync<ArgumentException>(() =>
            service.SetAsync(7, 1404, "madeUpFigure", true, "note", "ref", "user"));
    }
}
