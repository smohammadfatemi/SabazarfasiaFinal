using Microsoft.Extensions.Options;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class IssabelAmiConnectionServiceTests
{
    [Fact]
    public async Task DisabledIntegration_DoesNotAttemptNetworkConnection()
    {
        var service = new IssabelAmiConnectionService(Options.Create(new IssabelIntegrationOptions()));

        var result = await service.TestConnectionAsync();

        Assert.False(result.Succeeded);
        Assert.Contains("غیرفعال", result.Message);
    }

    [Fact]
    public async Task EnabledIntegration_RejectsCredentialLineBreaksBeforeConnecting()
    {
        var settings = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "127.0.0.1",
            Port = 5039,
            Username = "crm\r\nAction: Command",
            Secret = "secret",
            RequireTls = true
        };
        var service = new IssabelAmiConnectionService(Options.Create(settings));

        var result = await service.TestConnectionAsync();

        Assert.False(result.Succeeded);
        Assert.Contains("ناامن", result.Message);
    }

    [Fact]
    public async Task EnabledIntegration_RejectsPlainTextConfigurationBeforeConnecting()
    {
        var settings = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "127.0.0.1",
            Port = 5038,
            Username = "crm-readonly",
            Secret = "secret",
            RequireTls = false
        };
        var service = new IssabelAmiConnectionService(Options.Create(settings));

        var result = await service.TestConnectionAsync();

        Assert.False(result.Succeeded);
        Assert.Contains("ناامن", result.Message);
    }
}
