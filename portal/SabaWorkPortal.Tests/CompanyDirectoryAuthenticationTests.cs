using Microsoft.Extensions.Options;
using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyDirectoryAuthenticationTests
{
    private static ActiveDirectoryAuthenticator Create() =>
        new(Options.Create(new ActiveDirectoryOptions()));

    [Fact]
    public async Task DisabledCompanyDirectory_IsNotUsedForAuthentication()
    {
        var connection = new CompanyIntegrationConnection
        {
            Kind = CompanyIntegrationKind.ActiveDirectory,
            IsEnabled = false,
            Host = "192.168.10.20",
            Port = 636,
            UseTls = true,
            BaseDistinguishedName = "DC=example,DC=local",
            UserPrincipalSuffix = "example.local"
        };

        var profile = await Create().AuthenticateAsync(connection, "employee@example.local", "not-a-real-password");

        Assert.Null(profile);
    }

    [Fact]
    public async Task CompanyDirectory_RejectsAuthenticationWithoutTls()
    {
        var connection = new CompanyIntegrationConnection
        {
            Kind = CompanyIntegrationKind.ActiveDirectory,
            IsEnabled = true,
            Host = "192.168.10.20",
            Port = 389,
            UseTls = false,
            BaseDistinguishedName = "DC=example,DC=local",
            UserPrincipalSuffix = "example.local"
        };

        var profile = await Create().AuthenticateAsync(connection, "employee@example.local", "not-a-real-password");

        Assert.Null(profile);
    }

    [Fact]
    public async Task CompanyDirectory_RequiresSearchBase()
    {
        var connection = new CompanyIntegrationConnection
        {
            Kind = CompanyIntegrationKind.ActiveDirectory,
            IsEnabled = true,
            Host = "192.168.10.20",
            Port = 636,
            UseTls = true,
            BaseDistinguishedName = null,
            UserPrincipalSuffix = "example.local"
        };

        var profile = await Create().AuthenticateAsync(connection, "employee@example.local", "not-a-real-password");

        Assert.Null(profile);
    }
}