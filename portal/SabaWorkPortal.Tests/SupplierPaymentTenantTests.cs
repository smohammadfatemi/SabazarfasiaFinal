using Microsoft.EntityFrameworkCore;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class SupplierPaymentTenantTests
{
    private sealed class Scope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private static PortalDbContext Context(string database, int? companyId)
        => new(new DbContextOptionsBuilder<PortalDbContext>().UseInMemoryDatabase(database).Options, new Scope(companyId));

    [Fact]
    public async Task SupplierPayments_AreCompanyScoped_AndWriteBoundaryStampsCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = Context(database, 101))
        {
            companyA.SupplierPayments.Add(new SupplierPayment
            {
                PaymentNumber = "PAY-TEST-101",
                SupplierId = 10,
                CurrencyCode = "IRR",
                PaymentMethod = "BankTransfer",
                Amount = 1250m,
                CreatedByUserId = "user-a"
            });
            await companyA.SaveChangesAsync();
            Assert.Equal(101, (await companyA.SupplierPayments.SingleAsync()).CompanyId);
        }

        await using (var companyB = Context(database, 202))
            Assert.Empty(await companyB.SupplierPayments.ToListAsync());
        await using (var noCompany = Context(database, null))
            Assert.Empty(await noCompany.SupplierPayments.ToListAsync());
    }

    [Fact]
    public void SupplierPayment_EnforcesCompanyScopedSupplierAndUniqueNumber()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(SupplierPayment))!;
        var index = entity.GetIndexes().Single(x => x.IsUnique &&
            x.Properties.Any(p => p.Name == nameof(SupplierPayment.PaymentNumber)));
        Assert.Equal(new[] { nameof(SupplierPayment.CompanyId), nameof(SupplierPayment.PaymentNumber) },
            index.Properties.Select(x => x.Name));
        var supplierFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(ProcurementSupplier));
        Assert.Equal(new[] { nameof(SupplierPayment.CompanyId), nameof(SupplierPayment.SupplierId) },
            supplierFk.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(ProcurementSupplier.CompanyId), nameof(ProcurementSupplier.Id) },
            supplierFk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, supplierFk.DeleteBehavior);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public void SupplierPaymentAllocation_IsCompanyScopedAndBoundToPaymentAndInvoice()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(SupplierPaymentAllocation))!;
        var paymentFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(SupplierPayment));
        var invoiceFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(SupplierInvoice));
        Assert.Equal(new[] { nameof(SupplierPaymentAllocation.CompanyId), nameof(SupplierPaymentAllocation.SupplierPaymentId) },
            paymentFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Cascade, paymentFk.DeleteBehavior);
        Assert.Equal(new[] { nameof(SupplierPaymentAllocation.CompanyId), nameof(SupplierPaymentAllocation.SupplierInvoiceId) },
            invoiceFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, invoiceFk.DeleteBehavior);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }
}
