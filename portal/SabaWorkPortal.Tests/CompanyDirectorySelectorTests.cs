using SabaWorkPortal.Models;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyDirectorySelectorTests
{
    private static CompanyIntegrationConnection Directory(int id, string suffix, bool enabled = true) => new()
    {
        Id = id,
        CompanyId = id,
        Name = "AD " + id,
        Kind = CompanyIntegrationKind.ActiveDirectory,
        Host = $"dc{id}.example.local",
        Port = 636,
        UseTls = true,
        IsEnabled = enabled,
        BaseDistinguishedName = "DC=example,DC=local",
        UserPrincipalSuffix = suffix
    };

    [Fact]
    public void UPN_SelectsOnlyMatchingCompanyDirectory()
    {
        var a = Directory(1, "alpha.example.local");
        var b = Directory(2, "beta.example.local");

        var selected = CompanyDirectorySelector.SelectForUser(
            new[] { a, b }, "employee@BETA.example.local");

        Assert.Same(b, selected);
    }

    [Fact]
    public void PlainUsername_IsAllowedOnlyWhenExactlyOneDirectoryExists()
    {
        var only = Directory(1, "alpha.example.local");
        Assert.Same(only, CompanyDirectorySelector.SelectForUser(new[] { only }, "employee"));

        var ambiguous = CompanyDirectorySelector.SelectForUser(
            new[] { only, Directory(2, "beta.example.local") }, "employee");
        Assert.Null(ambiguous);
    }

    [Fact]
    public void UnknownOrAmbiguousUpnSuffix_IsRejected()
    {
        var a = Directory(1, "shared.example.local");
        var b = Directory(2, "shared.example.local");

        Assert.Null(CompanyDirectorySelector.SelectForUser(new[] { a, b }, "employee@shared.example.local"));
        Assert.Null(CompanyDirectorySelector.SelectForUser(new[] { a }, "employee@unknown.example.local"));
    }

    [Fact]
    public void DisabledOrUnencryptedDirectory_IsNeverSelected()
    {
        var disabled = Directory(1, "alpha.example.local", enabled: false);
        var selected = CompanyDirectorySelector.SelectForUser(new[] { disabled }, "employee");
        Assert.Null(selected);

        var plain = Directory(2, "beta.example.local");
        plain.UseTls = false;
        Assert.Null(CompanyDirectorySelector.SelectForUser(new[] { plain }, "employee"));
    }
}