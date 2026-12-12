using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyIntegrationConnectionTesterTests
{
    private readonly CompanyIntegrationConnectionTester tester = new();

    [Fact]
    public async Task ActiveDirectory_RejectsUnencryptedLdap()
    {
        var connection = new CompanyIntegrationConnection
        {
            Kind = CompanyIntegrationKind.ActiveDirectory,
            Host = "192.168.10.20",
            Port = 389,
            UseTls = false
        };

        var result = await tester.TestAsync(connection, null, CancellationToken.None);

        Assert.False(result.Succeeded);
        Assert.Contains("protected LDAP", result.Summary);
    }

    [Theory]
    [InlineData("http://api.example.test/health")]
    [InlineData("https://user:password@api.example.test/health")]
    [InlineData("https://localhost/health")]
    [InlineData("https://127.0.0.1/health")]
    [InlineData("https://224.0.0.1/health")]
    [InlineData("https://255.255.255.255/health")]
    public async Task RestApi_RejectsUnsafeEndpointUrls(string endpoint)
    {
        var connection = new CompanyIntegrationConnection
        {
            Kind = CompanyIntegrationKind.RestApi,
            Host = "api.example.test",
            Port = 443,
            UseTls = true,
            EndpointUrl = endpoint,
            AuthMode = CompanyIntegrationAuthMode.None
        };

        var result = await tester.TestAsync(connection, null, CancellationToken.None);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task ActiveDirectory_RejectsUnsupportedPortEvenWhenTlsFlagIsSet()
    {
        var connection = new CompanyIntegrationConnection
        {
            Kind = CompanyIntegrationKind.ActiveDirectory,
            Host = "192.168.10.20",
            Port = 1389,
            UseTls = true
        };

        var result = await tester.TestAsync(connection, null, CancellationToken.None);

        Assert.False(result.Succeeded);
    }
}