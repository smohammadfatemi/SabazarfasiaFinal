using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ProcurementTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string database, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>()
            .UseInMemoryDatabase(database).Options, new Scope(companyId));

    [Fact]
    public async Task SupplierDirectory_IsCompanyScoped_AndWriteBoundaryStampsCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = Context(database, 101))
        {
            companyA.ProcurementSuppliers.Add(new ProcurementSupplier
            {
                SupplierCode = "SUP-01",
                LegalName = "Supplier A",
                CreatedByUserId = "user-a"
            });
            await companyA.SaveChangesAsync();
            var supplier = await companyA.ProcurementSuppliers.SingleAsync();
            Assert.Equal(101, supplier.CompanyId);
        }

        await using (var companyB = Context(database, 202))
            Assert.Empty(await companyB.ProcurementSuppliers.ToListAsync());

        await using (var noCompany = Context(database, null))
            Assert.Empty(await noCompany.ProcurementSuppliers.ToListAsync());
    }

    [Fact]
    public void PurchaseRequestLine_UsesOnlyTheCompositeCompanyScopedInventoryForeignKey()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var itemForeignKeys = db.Model.FindEntityType(typeof(PurchaseRequestLine))!
            .GetForeignKeys()
            .Where(x => x.PrincipalEntityType.ClrType == typeof(InventoryItem))
            .ToArray();

        var fk = Assert.Single(itemForeignKeys);
        Assert.Equal(
            new[] { nameof(PurchaseRequestLine.CompanyId), nameof(PurchaseRequestLine.InventoryItemId) },
            fk.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(InventoryItem.CompanyId), nameof(InventoryItem.Id) },
            fk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, fk.DeleteBehavior);
    }

    [Fact]
    public void PurchaseRequestLine_UsesCompanyScopedParentRelationship()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var fk = db.Model.FindEntityType(typeof(PurchaseRequestLine))!
            .GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(PurchaseRequest));

        Assert.Equal(
            new[] { nameof(PurchaseRequestLine.CompanyId), nameof(PurchaseRequestLine.PurchaseRequestId) },
            fk.Properties.Select(x => x.Name));
        Assert.Equal(
            new[] { nameof(PurchaseRequest.CompanyId), nameof(PurchaseRequest.Id) },
            fk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Cascade, fk.DeleteBehavior);
    }

    [Fact]
    public async Task PurchaseRequests_AndTheirLines_AreIsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = Context(database, 101))
        {
            var request = new PurchaseRequest
            {
                RequestNumber = "PR-TEST-001",
                RequesterUserId = "requester-a",
                OwnerUserId = "requester-a",
                Purpose = "Raw material replenishment",
                RequiredByDate = DateTime.UtcNow.Date.AddDays(5),
                Lines =
                [
                    new PurchaseRequestLine
                    {
                        LineNumber = 1,
                        ItemDescription = "Aluminium sheet",
                        Unit = "kg",
                        RequestedQuantity = 250m,
                        CurrencyCode = "IRR"
                    }
                ]
            };
            companyA.PurchaseRequests.Add(request);
            await companyA.SaveChangesAsync();

            Assert.Equal(101, request.CompanyId);
            Assert.Equal(101, Assert.Single(request.Lines).CompanyId);
        }

        await using var companyB = Context(database, 202);
        Assert.Empty(await companyB.PurchaseRequests.ToListAsync());
        Assert.Empty(await companyB.PurchaseRequestLines.ToListAsync());
    }
}
