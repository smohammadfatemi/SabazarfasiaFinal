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
    [InlineData("pbx.internal.example", 65536, "crm-readonly", "secret", true)]
    [InlineData("pbx.internal.example", 5039, "", "secret", true)]
    [InlineData("pbx.internal.example", 5039, "crm-readonly", "", true)]
    [InlineData("pbx.internal.example", 5039, "crm-readonly", "secret", false)]
    [InlineData("https://pbx.internal.example", 5039, "crm-readonly", "secret", true)]
    [InlineData("pbx internal.example", 5039, "crm-readonly", "secret", true)]
    [InlineData("pbx.internal.example/path", 5039, "crm-readonly", "secret", true)]
    [InlineData("pbx\\internal", 5039, "crm-readonly", "secret", true)]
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

    [Theory]
    [InlineData("crm\\r\\nAction: Command", "secret")]
    [InlineData("crm-readonly", "secret\\r\\nEvents: on")]
    public void EnabledIntegration_RejectsLineBreaksInCredentials(string username, string secret)
    {
        var options = new IssabelIntegrationOptions
        {
            Enabled = true,
            Host = "pbx.internal.example",
            Port = 5039,
            Username = username,
            Secret = secret,
            RequireTls = true
        };

        var result = _validator.Validate(null, options);

        Assert.False(result.Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(61)]
    public void EnabledIntegration_RejectsOutOfRangeConnectionTimeout(int timeout)
    {
        var options = ValidOptions();
        options.ConnectTimeoutSeconds = timeout;

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(4)]
    [InlineData(3601)]
    public void EnabledIntegration_RejectsOutOfRangePollingInterval(int interval)
    {
        var options = ValidOptions();
        options.PollIntervalSeconds = interval;

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(5001)]
    public void EnabledIntegration_RejectsOutOfRangeBatchSize(int batchSize)
    {
        var options = ValidOptions();
        options.MaxEventsPerBatch = batchSize;

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    [Fact]
    public void EnabledIntegration_RejectsHostLongerThanDnsLimit()
    {
        var options = ValidOptions();
        options.Host = new string('a', 254);

        Assert.False(_validator.Validate(null, options).Succeeded);
    }

    private static IssabelIntegrationOptions ValidOptions() => new()
    {
        Enabled = true,
        Host = "pbx.internal.example",
        Port = 5039,
        Username = "crm-readonly",
        Secret = "secret",
        RequireTls = true,
        ConnectTimeoutSeconds = 10,
        PollIntervalSeconds = 30,
        MaxEventsPerBatch = 500
    };
}
