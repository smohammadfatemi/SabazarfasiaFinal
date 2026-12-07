using System.IO.Compression;
using System.Security.Cryptography;
using System.Security.Claims;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Routing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using SabaWorkPortal.Data;
using SabaWorkPortal.Models;
using SabaWorkPortal.Pages.CRM;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.IntegrationTests;

public sealed class CrmQuotationLifecycleIntegrationTests
{
    private sealed class TestCompanyScope(int? companyId) : ICompanyScope
    {
        public int? CompanyId { get; } = companyId;
    }

    private sealed class TestWebHostEnvironment(string root) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = "SabaWorkPortal.IntegrationTests";
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string WebRootPath { get; set; } = root;
        public string EnvironmentName { get; set; } = "Testing";
        public string ContentRootPath { get; set; } = root;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static string ConnectionString
    {
        get
        {
            var value = Environment.GetEnvironmentVariable("ConnectionStrings__Portal")
                ?? throw new InvalidOperationException("ConnectionStrings__Portal must target the local disposable SQL Server database.");
            var connection = new SqlConnectionStringBuilder(value);
            if (!string.Equals(connection.DataSource, "127.0.0.1,1433", StringComparison.OrdinalIgnoreCase) ||
                !string.Equals(connection.InitialCatalog, "WorkPortalIntegration", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Refusing CRM integration tests unless they target the local WorkPortalIntegration database.");
            return value;
        }
    }

    private static int NewCompanyId() => RandomNumberGenerator.GetInt32(1_000_000, 2_000_000_000);

    private static PortalDbContext CreateContext(int? companyId)
    {
        var options = new DbContextOptionsBuilder<PortalDbContext>()
            .UseSqlServer(ConnectionString)
            .Options;
        return new PortalDbContext(options, new TestCompanyScope(companyId));
    }

    private static void ConfigurePageContext(PageModel model, string userId, bool isAdmin = false)
    {
        var claims = new List<Claim> { new(ClaimTypes.NameIdentifier, userId) };
        if (isAdmin) claims.Add(new Claim(ClaimTypes.Role, "CompanyAdmin"));
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(claims, "integration-test"))
        };
        model.PageContext = new PageContext(new ActionContext(httpContext, new RouteData(), new PageActionDescriptor()));
    }

    private static async Task CleanupAsync(params int[] companyIds)
    {
        await using var cleanup = CreateContext(null);
        foreach (var companyId in companyIds)
        {
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationApprovals] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationAuditEvents] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationTechnicalSpecifications] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotationLines] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmQuotations] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmPriceRequests] WHERE [CompanyId] = {companyId};");
            await cleanup.Database.ExecuteSqlInterpolatedAsync(
                $"DELETE FROM [CrmCustomers] WHERE [CompanyId] = {companyId};");
        }
    }

    [Fact]
    public async Task SqlServer_QuotationLifecycleSupportsDraftEditTwoPersonApprovalRevisionRejectionAndPrint()
    {
        var companyId = NewCompanyId();
        var otherCompanyId = NewCompanyId();
        while (otherCompanyId == companyId) otherCompanyId = NewCompanyId();
        var contentRoot = Path.Combine(Path.GetTempPath(), "SabaWorkPortalIntegration", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(contentRoot);

        try
        {
            int quotationId;
            await using (var db = CreateContext(companyId))
            {
                var customer = new CrmCustomer
                {
                    Name = $"Quotation integration customer {Guid.NewGuid():N}",
                    OwnerUserId = "quotation-owner"
                };
                db.CrmCustomers.Add(customer);
                await db.SaveChangesAsync();
                var request = new CrmPriceRequest
                {
                    CustomerId = customer.Id,
                    Customer = customer,
                    TrackingCode = $"IT-{Guid.NewGuid():N}",
                    OwnerUserId = "quotation-owner",
                    CreatedByUserId = "quotation-owner",
                    Subject = "Lifecycle integration",
                    Description = "Disposable SQL integration record"
                };
                db.CrmPriceRequests.Add(request);
                await db.SaveChangesAsync();

                var create = new QuotationsModel(db)
                {
                    PriceRequestId = request.Id,
                    CurrencyCode = "IRR",
                    ValidityDays = 30,
                    BuyerContact = "buyer",
                    PaymentTerms = "Net 30",
                    DeliveryTerms = "Delivered",
                    CommercialNotes = "Initial draft",
                    Lines =
                    [
                        new QuotationsModel.LineInput
                        {
                            Name = "Copper cable",
                            ProductGroup = "Electrical",
                            ProductCode = "CC-01",
                            Description = "Integration item",
                            Unit = "m",
                            Quantity = 2,
                            UnitPrice = 100,
                            Discount = 10,
                            Tax = 5
                        }
                    ]
                };
                ConfigurePageContext(create, "quotation-owner");
                Assert.IsType<RedirectToPageResult>(await create.OnPostCreateAsync(CancellationToken.None));
                quotationId = await db.CrmQuotations.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.PriceRequestId == request.Id)
                    .Select(x => x.Id).SingleAsync();
            }

            var environment = new TestWebHostEnvironment(contentRoot);
            await using (var db = CreateContext(companyId))
            {
                var details = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(details, "quotation-owner");
                Assert.IsType<PageResult>(await details.OnGetAsync(quotationId, CancellationToken.None));
                details.Edit.CurrencyCode = "USD";
                details.Edit.BuyerContact = "updated buyer";
                details.Edit.Lines[0].Quantity = 3;
                details.Edit.Lines[0].Discount = 10;
                details.Edit.Lines[0].Tax = 6;
                details.Edit.Lines[0].Specifications.Add(new QuotationDetailsModel.DraftSpecificationInput
                {
                    Name = "Gauge",
                    Value = "4",
                    Unit = "mm",
                    SourceNote = "customer"
                });
                Assert.IsType<RedirectToPageResult>(
                    await details.OnPostUpdateDraftAsync(quotationId, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var updated = await db.CrmQuotations.AsNoTracking()
                    .Include(x => x.Lines).ThenInclude(x => x.TechnicalSpecifications)
                    .SingleAsync(x => x.Id == quotationId);
                Assert.Equal(CrmQuotationStatus.Draft, updated.Status);
                Assert.Equal("USD", updated.CurrencyCode);
                Assert.Equal("updated buyer", updated.BuyerContact);
                Assert.Equal(296m, updated.GrandTotal);
                Assert.Equal("4", updated.Lines.Single().TechnicalSpecifications.Single().Value);

                var submit = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(submit, "quotation-owner");
                Assert.IsType<RedirectToPageResult>(
                    await submit.OnPostSubmitForApprovalAsync(quotationId, CancellationToken.None));
                submit.Edit.CurrencyCode = "EUR";
                Assert.IsType<BadRequestObjectResult>(
                    await submit.OnPostUpdateDraftAsync(quotationId, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var commercial = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(commercial, "commercial-reviewer", isAdmin: true);
                commercial.ApprovalComments = "Commercially approved";
                Assert.IsType<RedirectToPageResult>(
                    await commercial.OnPostCommercialDecisionAsync(quotationId, true, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var sameReviewer = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(sameReviewer, "commercial-reviewer", isAdmin: true);
                Assert.IsType<BadRequestObjectResult>(
                    await sameReviewer.OnPostFinanceDecisionAsync(quotationId, true, CancellationToken.None));

                var finance = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(finance, "finance-reviewer", isAdmin: true);
                finance.ApprovalComments = "Finance approved";
                Assert.IsType<RedirectToPageResult>(
                    await finance.OnPostFinanceDecisionAsync(quotationId, true, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var send = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(send, "finance-reviewer", isAdmin: true);
                Assert.IsType<RedirectToPageResult>(
                    await send.OnPostMarkSentToCustomerAsync(quotationId, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var prematureRevision = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(prematureRevision, "quotation-owner");
                Assert.IsType<BadRequestObjectResult>(
                    await prematureRevision.OnPostRecordCustomerResponseAsync(
                        quotationId, accepted: true, CancellationToken.None));
                var response = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(response, "company-admin", isAdmin: true);
                response.CustomerResponseNotes = "Customer accepted quotation reference PO-IT-01";
                Assert.IsType<RedirectToPageResult>(
                    await response.OnPostRecordCustomerResponseAsync(
                        quotationId, accepted: true, CancellationToken.None));
                Assert.Equal(CrmQuotationStatus.Accepted,
                    await db.CrmQuotations.Where(x => x.Id == quotationId)
                        .Select(x => x.Status).SingleAsync());
                Assert.Contains("CustomerAccepted",
                    await db.CrmQuotationAuditEvents.Where(x => x.QuotationId == quotationId)
                        .Select(x => x.ActionKey).ToListAsync());
            }

            int revisionId;
            await using (var db = CreateContext(companyId))
            {
                var revise = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(revise, "quotation-owner");
                Assert.IsType<RedirectToPageResult>(
                    await revise.OnPostCreateRevisionAsync(quotationId, CancellationToken.None));
                revisionId = await db.CrmQuotations.AsNoTracking()
                    .Where(x => x.CompanyId == companyId && x.SupersedesQuotationId == quotationId)
                    .Select(x => x.Id).SingleAsync();
                Assert.Equal(CrmQuotationStatus.Superseded,
                    await db.CrmQuotations.Where(x => x.Id == quotationId).Select(x => x.Status).SingleAsync());
            }

            await using (var db = CreateContext(companyId))
            {
                var submitRevision = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(submitRevision, "quotation-owner");
                Assert.IsType<RedirectToPageResult>(
                    await submitRevision.OnPostSubmitForApprovalAsync(revisionId, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var reject = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(reject, "second-commercial-reviewer", isAdmin: true);
                reject.ApprovalComments = "Rejected in integration test";
                Assert.IsType<RedirectToPageResult>(
                    await reject.OnPostCommercialDecisionAsync(revisionId, false, CancellationToken.None));
            }

            var templateDirectory = Path.Combine(contentRoot, "App_Data", "CrmQuotationTemplates", companyId.ToString());
            Directory.CreateDirectory(templateDirectory);
            await File.WriteAllBytesAsync(
                Path.Combine(templateDirectory, "active-template.docx"),
                CrmQuotationDocumentService.CreateStarterTemplate());

            await using (var db = CreateContext(companyId))
            {
                var details = new QuotationDetailsModel(db, environment);
                ConfigurePageContext(details, "quotation-owner");
                Assert.IsType<PageResult>(await details.OnGetAsync(revisionId, CancellationToken.None));
                Assert.Equal(CrmQuotationStatus.Rejected.ToString(), details.Status);
                Assert.Equal(296m, details.Total);
                Assert.Contains(details.Lines.Single().Specs, spec => spec.Label == "Gauge" && spec.Value == "4");

                var download = Assert.IsType<FileContentResult>(
                    await details.OnGetDownloadDocxAsync(revisionId, CancellationToken.None));
                Assert.Equal("application/vnd.openxmlformats-officedocument.wordprocessingml.document", download.ContentType);
                using var archive = new ZipArchive(new MemoryStream(download.FileContents), ZipArchiveMode.Read);
                Assert.NotNull(archive.GetEntry("word/document.xml"));
            }

            await using (var otherTenant = CreateContext(otherCompanyId))
            {
                var foreignRead = new QuotationDetailsModel(otherTenant, environment);
                ConfigurePageContext(foreignRead, "quotation-owner");
                Assert.IsType<NotFoundResult>(
                    await foreignRead.OnGetAsync(revisionId, CancellationToken.None));
            }

            await using (var db = CreateContext(companyId))
            {
                var auditActions = await db.CrmQuotationAuditEvents.AsNoTracking()
                    .Where(x => x.QuotationId == revisionId).Select(x => x.ActionKey).ToListAsync();
                Assert.Contains("RevisionCreated", auditActions);
                Assert.Contains("SubmittedForCommercialApproval", auditActions);
                Assert.Contains("CommercialRejected", auditActions);
                Assert.Equal(2, await db.CrmQuotationApprovals.CountAsync(x => x.QuotationId == quotationId));
                Assert.Equal(1, await db.CrmQuotationApprovals.CountAsync(x => x.QuotationId == revisionId));
            }
        }
        finally
        {
            try
            {
                await CleanupAsync(companyId, otherCompanyId);
            }
            finally
            {
                if (Directory.Exists(contentRoot)) Directory.Delete(contentRoot, recursive: true);
            }
        }
    }
}
