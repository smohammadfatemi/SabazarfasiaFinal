using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class MoadianConnectionServiceTests
{
    [Fact]
    public async Task TestConnection_ParsesNonceAndExpiryFromOfficialV2Endpoint()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                """{"nonce":"test-nonce-123","expDate":"2026-12-30T16:26:17.078Z"}""",
                Encoding.UTF8,
                "application/json")
        });
        using var client = new HttpClient(handler);
        var service = new MoadianConnectionService(
            client,
            Options.Create(new MoadianOptions()));

        var result = await service.TestConnectionAsync();

        Assert.True(result.IsReachable);
        Assert.False(result.IsAuthenticated);
        Assert.Equal(new DateTimeOffset(2026, 12, 30, 16, 26, 17, 78, TimeSpan.Zero), result.NonceExpiresAtUtc);
        Assert.Equal(new Uri("https://tp.tax.gov.ir/requestsmanager/api/v2/nonce"), handler.LastRequestUri);
    }

    [Fact]
    public async Task TestConnection_ReportsHttpFailureWithoutClaimingConnectivity()
    {
        using var client = new HttpClient(new StubHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        var service = new MoadianConnectionService(client, Options.Create(new MoadianOptions()));

        var result = await service.TestConnectionAsync();

        Assert.False(result.IsReachable);
        Assert.False(result.IsAuthenticated);
        Assert.Contains("503", result.Message);
    }

    [Fact]
    public async Task TestConnection_RejectsNonOfficialOrNonHttpsHosts()
    {
        using var client = new HttpClient(new StubHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.OK)));
        var service = new MoadianConnectionService(
            client,
            Options.Create(new MoadianOptions { BaseUrl = "http://example.com" }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.TestConnectionAsync());
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> responseFactory) : HttpMessageHandler
    {
        public Uri? LastRequestUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            LastRequestUri = request.RequestUri;
            return Task.FromResult(responseFactory(request));
        }
    }
}
