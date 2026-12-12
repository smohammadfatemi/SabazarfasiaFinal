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
    public void SupplierInvoice_UsesUniqueSupplierDocumentNumberWithinCompany()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(SupplierInvoice))!;
        var index = entity.GetIndexes().Single(x => x.IsUnique &&
            x.Properties.Any(p => p.Name == nameof(SupplierInvoice.SupplierInvoiceNumber)));
        Assert.Equal(new[] { nameof(SupplierInvoice.CompanyId), nameof(SupplierInvoice.SupplierId), nameof(SupplierInvoice.SupplierInvoiceNumber) },
            index.Properties.Select(x => x.Name));
    }

    [Fact]
    public void SupplierInvoice_UsesCompanyScopedSupplierAndPurchaseOrderForeignKeys()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(SupplierInvoice))!;
        var supplierFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(ProcurementSupplier));
        var orderFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(PurchaseOrder));
        Assert.Equal(new[] { nameof(SupplierInvoice.CompanyId), nameof(SupplierInvoice.SupplierId) },
            supplierFk.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(SupplierInvoice.CompanyId), nameof(ProcurementSupplier.Id) },
            supplierFk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, supplierFk.DeleteBehavior);
        Assert.Equal(new[] { nameof(SupplierInvoice.CompanyId), nameof(SupplierInvoice.PurchaseOrderId) },
            orderFk.Properties.Select(x => x.Name));
        Assert.Equal(new[] { nameof(PurchaseOrder.CompanyId), nameof(PurchaseOrder.Id) },
            orderFk.PrincipalKey.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, orderFk.DeleteBehavior);
    }

    [Fact]
    public void SupplierInvoiceLine_IsCompanyScopedAndBoundToItsInvoiceAndOrderLine()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(SupplierInvoiceLine))!;
        var invoiceFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(SupplierInvoice));
        var orderLineFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(PurchaseOrderLine));
        Assert.Equal(new[] { nameof(SupplierInvoiceLine.CompanyId), nameof(SupplierInvoiceLine.SupplierInvoiceId) },
            invoiceFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Cascade, invoiceFk.DeleteBehavior);
        Assert.Equal(new[] { nameof(SupplierInvoiceLine.CompanyId), nameof(SupplierInvoiceLine.PurchaseOrderLineId) },
            orderLineFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, orderLineFk.DeleteBehavior);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    [Fact]
    public async Task SupplierInvoices_AreCompanyScoped_AndWriteBoundaryStampsCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = Context(database, 101))
        {
            companyA.SupplierInvoices.Add(new SupplierInvoice {
                SupplierId = 1, PurchaseOrderId = 1, SupplierInvoiceNumber = "INV-101",
                CurrencyCode = "IRR", RecordedByUserId = "user-a"
            });
            await companyA.SaveChangesAsync();
            Assert.Equal(101, (await companyA.SupplierInvoices.SingleAsync()).CompanyId);
        }
        await using (var companyB = Context(database, 202))
            Assert.Empty(await companyB.SupplierInvoices.ToListAsync());
        await using (var noCompany = Context(database, null))
            Assert.Empty(await noCompany.SupplierInvoices.ToListAsync());
    }
    [Fact]
    public void PurchaseRequestLines_EnforceUniqueLineNumbersWithinCompanyRequest()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var index = db.Model.FindEntityType(typeof(PurchaseRequestLine))!
            .GetIndexes()
            .Single(x => x.IsUnique && x.Properties.Any(p => p.Name == nameof(PurchaseRequestLine.LineNumber)));

        Assert.Equal(
            new[] { nameof(PurchaseRequestLine.CompanyId), nameof(PurchaseRequestLine.PurchaseRequestId), nameof(PurchaseRequestLine.LineNumber) },
            index.Properties.Select(x => x.Name));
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
    public void ServiceAcceptance_IsUniquePerCompanyPurchaseOrderLine()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(ProcurementServiceAcceptance))!;
        var index = entity.GetIndexes().Single(x => x.IsUnique && x.Properties.Any(p => p.Name == nameof(ProcurementServiceAcceptance.PurchaseOrderLineId)));
        Assert.Equal(new[] { nameof(ProcurementServiceAcceptance.CompanyId), nameof(ProcurementServiceAcceptance.PurchaseOrderLineId) },
            index.Properties.Select(x => x.Name));
        var fk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(PurchaseOrderLine));
        Assert.Equal(new[] { nameof(ProcurementServiceAcceptance.CompanyId), nameof(ProcurementServiceAcceptance.PurchaseOrderLineId) },
            fk.Properties.Select(x => x.Name));
    }
    [Fact]
    public void GoodsReceiptLines_AreBoundToPurchaseOrderInventoryLotAndMovementWithinCompany()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var entity = db.Model.FindEntityType(typeof(ProcurementGoodsReceiptLine))!;
        var lotFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(InventoryLot));
        Assert.Equal(new[] { nameof(ProcurementGoodsReceiptLine.CompanyId), nameof(ProcurementGoodsReceiptLine.InventoryItemId), nameof(ProcurementGoodsReceiptLine.InventoryLotId) },
            lotFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, lotFk.DeleteBehavior);
        var movementFk = entity.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(InventoryMovement));
        Assert.Equal(new[] { nameof(ProcurementGoodsReceiptLine.CompanyId), nameof(ProcurementGoodsReceiptLine.InventoryMovementId) },
            movementFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, movementFk.DeleteBehavior);
        var receiptIndex = db.Model.FindEntityType(typeof(ProcurementGoodsReceipt))!.GetIndexes()
            .Single(x => x.IsUnique && x.Properties.Any(p => p.Name == nameof(ProcurementGoodsReceipt.ReceiptNumber)));
        Assert.Equal(new[] { nameof(ProcurementGoodsReceipt.CompanyId), nameof(ProcurementGoodsReceipt.ReceiptNumber) },
            receiptIndex.Properties.Select(x => x.Name));
    }
    [Fact]
    public void PurchaseOrders_EnforceCompanyScopedSourceLinksAndUniqueOrderNumbers()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var order = db.Model.FindEntityType(typeof(PurchaseOrder))!;
        var unique = order.GetIndexes().Single(x => x.IsUnique && x.Properties.Any(p => p.Name == nameof(PurchaseOrder.OrderNumber)));
        Assert.Equal(new[] { nameof(PurchaseOrder.CompanyId), nameof(PurchaseOrder.OrderNumber) }, unique.Properties.Select(x => x.Name));
        var rfqFk = order.GetForeignKeys().Single(x => x.PrincipalEntityType.ClrType == typeof(ProcurementRfq));
        Assert.Equal(new[] { nameof(PurchaseOrder.CompanyId), nameof(PurchaseOrder.RfqId) }, rfqFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, rfqFk.DeleteBehavior);
        var quoteLineFk = db.Model.FindEntityType(typeof(PurchaseOrderLine))!.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(ProcurementQuotationLine));
        Assert.Equal(new[] { nameof(PurchaseOrderLine.CompanyId), nameof(PurchaseOrderLine.QuotationLineId) },
            quoteLineFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, quoteLineFk.DeleteBehavior);
    }
    [Fact]
    public void RfqAndQuotationRelationships_AreCompanyScopedAndUnique()
    {
        using var db = Context(Guid.NewGuid().ToString("N"), 101);
        var rfqIndex = db.Model.FindEntityType(typeof(ProcurementRfq))!.GetIndexes()
            .Single(x => x.IsUnique && x.Properties.Any(p => p.Name == nameof(ProcurementRfq.PurchaseRequestId)));
        Assert.Equal(new[] { nameof(ProcurementRfq.CompanyId), nameof(ProcurementRfq.PurchaseRequestId) },
            rfqIndex.Properties.Select(x => x.Name));

        var invitationIndex = db.Model.FindEntityType(typeof(ProcurementRfqInvitation))!.GetIndexes()
            .Single(x => x.IsUnique && x.Properties.Any(p => p.Name == nameof(ProcurementRfqInvitation.SupplierId)));
        Assert.Equal(new[] { nameof(ProcurementRfqInvitation.CompanyId), nameof(ProcurementRfqInvitation.RfqId), nameof(ProcurementRfqInvitation.SupplierId) },
            invitationIndex.Properties.Select(x => x.Name));

        var quotationLineFk = db.Model.FindEntityType(typeof(ProcurementQuotationLine))!.GetForeignKeys()
            .Single(x => x.PrincipalEntityType.ClrType == typeof(PurchaseRequestLine));
        Assert.Equal(new[] { nameof(ProcurementQuotationLine.CompanyId), nameof(ProcurementQuotationLine.PurchaseRequestLineId) },
            quotationLineFk.Properties.Select(x => x.Name));
        Assert.Equal(DeleteBehavior.Restrict, quotationLineFk.DeleteBehavior);
    }

    [Fact]
    public async Task RfqAndQuotationData_IsolatedByCompany()
    {
        var database = Guid.NewGuid().ToString("N");
        await using (var companyA = Context(database, 101))
        {
            var request = new PurchaseRequest { RequestNumber = "PR-RFQ-101", RequesterUserId = "requester", OwnerUserId = "requester",
                Purpose = "RFQ isolation test", RequiredByDate = DateTime.UtcNow.Date.AddDays(3) };
            companyA.PurchaseRequests.Add(request);
            var supplier = new ProcurementSupplier { SupplierCode = "SUP-RFQ", LegalName = "Supplier", CreatedByUserId = "creator" };
            companyA.ProcurementSuppliers.Add(supplier);
            await companyA.SaveChangesAsync();
            var line = new PurchaseRequestLine { CompanyId = 101, PurchaseRequestId = request.Id, LineNumber = 1,
                ItemDescription = "Test material", Unit = "kg", RequestedQuantity = 10, CurrencyCode = "IRR" };
            companyA.PurchaseRequestLines.Add(line);
            await companyA.SaveChangesAsync();
            var rfq = new ProcurementRfq { PurchaseRequestId = request.Id, RfqNumber = "RFQ-TEST-101",
                ClosingAtUtc = DateTime.UtcNow.AddDays(3), CreatedByUserId = "creator" };
            rfq.Invitations.Add(new ProcurementRfqInvitation { CompanyId = 101, SupplierId = supplier.Id, InvitedByUserId = "creator" });
            companyA.ProcurementRfqs.Add(rfq);
            await companyA.SaveChangesAsync();
            var quotation = new ProcurementQuotation { CompanyId = 101, RfqId = rfq.Id, SupplierId = supplier.Id,
                QuotationNumber = "Q-101", RecordedByUserId = "buyer", CurrencyCode = "IRR" };
            quotation.Lines.Add(new ProcurementQuotationLine { CompanyId = 101, PurchaseRequestLineId = line.Id,
                UnitPrice = 120m, LeadTimeDays = 4 });
            companyA.ProcurementQuotations.Add(quotation);
            await companyA.SaveChangesAsync();
            Assert.Equal(101, rfq.CompanyId);
            Assert.Equal(101, quotation.CompanyId);
            Assert.All(quotation.Lines, x => Assert.Equal(101, x.CompanyId));
        }
        await using var companyB = Context(database, 202);
        Assert.Empty(await companyB.ProcurementRfqs.ToListAsync());
        Assert.Empty(await companyB.ProcurementRfqInvitations.ToListAsync());
        Assert.Empty(await companyB.ProcurementQuotations.ToListAsync());
        Assert.Empty(await companyB.ProcurementQuotationLines.ToListAsync());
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
                    },
                    new PurchaseRequestLine
                    {
                        LineNumber = 2,
                        ItemDescription = "Steel fasteners",
                        Unit = "pcs",
                        RequestedQuantity = 1200m,
                        CurrencyCode = "IRR",
                        TechnicalSpecification = "M8, zinc plated",
                        SpecificationRevision = "REV-A"
                    }
                ]
            };
            companyA.PurchaseRequests.Add(request);
            await companyA.SaveChangesAsync();

            Assert.Equal(101, request.CompanyId);
            Assert.Equal(2, request.Lines.Count);
            Assert.All(request.Lines, line => Assert.Equal(101, line.CompanyId));
            Assert.Equal(new[] { 1, 2 }, request.Lines.OrderBy(x => x.LineNumber).Select(x => x.LineNumber).ToArray());
        }

        await using var companyB = Context(database, 202);
        Assert.Empty(await companyB.PurchaseRequests.ToListAsync());
        Assert.Empty(await companyB.PurchaseRequestLines.ToListAsync());
    }
}
