using Microsoft.AspNetCore.DataProtection;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CompanyIntegrationSecretProtectorTests
{
    [Fact]
    public void Secret_IsProtectedAndCanBeRecoveredOnlyThroughProtector()
    {
        var protector = new CompanyIntegrationSecretProtector(new EphemeralDataProtectionProvider());
        const string secret = "sample-api-token-that-must-not-be-stored-plain";

        var encrypted = protector.Protect(secret);

        Assert.NotEqual(secret, encrypted);
        Assert.DoesNotContain(secret, encrypted, StringComparison.Ordinal);
        Assert.Equal(secret, protector.TryUnprotect(encrypted));
        Assert.Null(protector.TryUnprotect("not-a-valid-protected-payload"));
    }
}