using Microsoft.Extensions.Options;
using SabaWorkPortal.Services;
using TaxCollectData.Library.Dto;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MoadianInvoiceSubmissionServiceTests
{
    [Fact]
    public async Task SendAsync_RejectsMissingTaxConfigurationBeforeCallingExternalApi()
    {
        var service = new MoadianInvoiceSubmissionService(
            Options.Create(new MoadianOptions()));

        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.SendAsync(new[] { ValidInvoice() }));

        Assert.Contains("شناسه حافظه مالیاتی", exception.Message);
    }

    [Fact]
    public async Task SendAsync_RejectsInvoiceWithoutTaxId()
    {
        var service = new MoadianInvoiceSubmissionService(
            Options.Create(new MoadianOptions()));

        var invoice = ValidInvoice();
        invoice.Header!.taxid = string.Empty;

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendAsync(new[] { invoice }));
    }

    [Fact]
    public async Task SendAsync_RejectsInvoiceWithoutLines()
    {
        var service = new MoadianInvoiceSubmissionService(
            Options.Create(new MoadianOptions()));

        var invoice = ValidInvoice();
        invoice.Body = [];

        await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendAsync(new[] { invoice }));
    }

    [Fact]
    public async Task SendAsync_RejectsBatchLargerThanApiLimit()
    {
        var service = new MoadianInvoiceSubmissionService(
            Options.Create(new MoadianOptions()));

        var invoices = Enumerable.Range(0, 1001)
            .Select(_ => ValidInvoice())
            .ToArray();

        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => service.SendAsync(invoices));

        Assert.Contains("1000", exception.Message);
    }

    private static InvoiceDto ValidInvoice() => new()
    {
        Header = new HeaderDto
        {
            taxid = "sample-tax-id",
            indatim = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
            ins = 1
        },
        Body =
        [
            new BodyItemDto
            {
                sstid = "1234567890123",
                am = 1m,
                fee = 100m
            }
        ]
    };
}
