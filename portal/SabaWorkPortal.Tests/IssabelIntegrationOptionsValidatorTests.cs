using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class IssabelIntegrationOptionsValidatorTests
{
    private readonly IssabelIntegrationOptionsValidator _validator = new();

    [Fact]
    public void DisabledIntegration_DoesNotRequireCredentialsOrEndpoint()
    {
        var result = _validator.Validate(null, new IssabelIntegrationOptions());

        Assert.True(result.Succeeded);
    }

    [Fact]
    public void EnabledIntegration_AcceptsCompleteTlsConfiguration()
    {
        var options = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "pbx.internal.example",
            Port = 5039,
            Username = "crm-readonly",
            Secret = "provided-by-deployment-secret-store",
            RequireTls = true,
            ConnectTimeoutSeconds = 10,
            PollIntervalSeconds = 30,
            MaxEventsPerBatch = 500
        };

        var result = _validator.Validate(null, options);

        Assert.True(result.Succeeded);
    }

    [Theory]
    [InlineData("", 5039, "crm-readonly", "secret", true)]
    [InlineData("pbx.internal.example", 0, "crm-readonly", "secret", true)]
    [InlineData("pbx.internal.example", 5039, "", "secret", true)]
    [InlineData("pbx.internal.example", 5039, "crm-readonly", "", true)]
    [InlineData("pbx.internal.example", 5039, "crm-readonly", "secret", false)]
    [InlineData("https://pbx.internal.example", 5039, "crm-readonly", "secret", true)]
    public void EnabledIntegration_RejectsMissingOrUnsafeConnectionSettings(
        string host, int port, string username, string secret, bool requireTls)
    {
        var options = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = host,
            Port = port,
            Username = username,
            Secret = secret,
            RequireTls = requireTls
        };

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public void EnabledIntegration_RejectsOutOfRangePollingAndBatchSettings()
    {
        var options = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "pbx.internal.example",
            Port = 5039,
            Username = "crm-readonly",
            Secret = "secret",
            RequireTls = true,
            PollIntervalSeconds = 1,
            MaxEventsPerBatch = 10000
        };

        Assert.False(_validator.Validate(null, options).Succeeded);
    }
}
