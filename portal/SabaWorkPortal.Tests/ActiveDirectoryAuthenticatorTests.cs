using Microsoft.Extensions.Options;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class ActiveDirectoryAuthenticatorTests
{
    private static ActiveDirectoryAuthenticator Create(ActiveDirectoryOptions options) =>
        new(Options.Create(options));

    [Fact]
    public void Enabled_IsFalseWhenTlsIsDisabled()
    {
        var authenticator = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            Server = "ad.example.test",
            Port = 389,
            UseSsl = false,
            BaseDn = "DC=example,DC=test"
        });

        Assert.False(authenticator.Enabled);
    }

    [Fact]
    public void Enabled_IsTrueForProtectedSaslNegotiateOnLdap389()
    {
        var authenticator = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            Server = "dc.example.test",
            Port = 389,
            UseSsl = false,
            UseNegotiateOnLdap = true,
            BaseDn = "DC=example,DC=test"
        });

        Assert.True(authenticator.Enabled);
    }

    [Fact]
    public void Enabled_IsFalseForSaslNegotiateOnUnsupportedPort()
    {
        var authenticator = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            Server = "dc.example.test",
            Port = 636,
            UseSsl = false,
            UseNegotiateOnLdap = true,
            BaseDn = "DC=example,DC=test"
        });

        Assert.False(authenticator.Enabled);
    }

    [Fact]
    public void Enabled_IsFalseWhenServerOrBaseDnIsMissing()
    {
        var missingServer = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            UseSsl = true,
            BaseDn = "DC=example,DC=test"
        });
        var missingBaseDn = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            Server = "ad.example.test",
            UseSsl = true
        });

        Assert.False(missingServer.Enabled);
        Assert.False(missingBaseDn.Enabled);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(65536)]
    public void Enabled_IsFalseWhenPortIsOutsideTcpRange(int port)
    {
        var authenticator = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            Server = "ad.example.test",
            Port = port,
            UseSsl = true,
            BaseDn = "DC=example,DC=test"
        });

        Assert.False(authenticator.Enabled);
    }

    [Fact]
    public async Task AuthenticateAsync_DoesNotAttemptInsecureLdapWhenTlsIsDisabled()
    {
        var authenticator = Create(new ActiveDirectoryOptions
        {
            Enabled = true,
            Server = "ad.example.test",
            Port = 389,
            UseSsl = false,
            BaseDn = "DC=example,DC=test"
        });

        var profile = await authenticator.AuthenticateAsync("employee", "NotARealPassword");

        Assert.Null(profile);
    }
}
