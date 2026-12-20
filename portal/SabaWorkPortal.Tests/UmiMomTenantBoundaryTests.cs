using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomTenantBoundaryTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string name, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(name).Options, new Scope(companyId));

    [Fact]
    public async Task Market_Intelligence_Is_Company_Scoped_And_Assigned_On_Write()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using (var writer = Context(dbName, 41))
        {
            writer.UmiMomMarketIntelligenceRecords.Add(new UmiMomMarketIntelligence
            {
                CompanyId = 999,
                ProductCode = "P-1",
                ProductName = "Product",
                MarketSegment = "Industrial",
                RegionCode = "IR",
                UnitCode = "kg",
                PeriodStart = new DateOnly(2026, 1, 1),
                PeriodEnd = new DateOnly(2026, 1, 31),
                ForecastQuantity = 100,
                LowerQuantity = 80,
                UpperQuantity = 120,
                SourceName = "Test",
                ModelVersion = "test-1",
                CreatedByUserId = "user"
            });
            await writer.SaveChangesAsync();
            Assert.Equal(41, await writer.UmiMomMarketIntelligenceRecords.Select(x => x.CompanyId).SingleAsync());
        }

        await using var otherCompany = Context(dbName, 42);
        Assert.Empty(await otherCompany.UmiMomMarketIntelligenceRecords.ToListAsync());
    }

    [Fact]
    public async Task Decision_Approval_Is_Append_Only()
    {
        var dbName = Guid.NewGuid().ToString("N");
        await using (var writer = Context(dbName, 7))
        {
            writer.UmiMomDecisionApprovals.Add(new UmiMomDecisionApproval
            {
                CompanyId = 7,
                SubjectType = "OrderEvaluation",
                SubjectId = 1,
                Decision = UmiMomApprovalDecision.Approve,
                ApproverUserId = "approver-1",
                ApproverRole = "FinanceManager",
                Reason = "Reviewed"
            });
            await writer.SaveChangesAsync();
        }

        await using var editor = Context(dbName, 7);
        var approval = await editor.UmiMomDecisionApprovals.SingleAsync();
        approval.Reason = "Changed";
        await Assert.ThrowsAsync<InvalidOperationException>(() => editor.SaveChangesAsync());
    }
}
