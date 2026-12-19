using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class PortalMenuKeyTests
{
    [Fact]
    public void Permission_keys_must_exist_in_the_catalog()
    {
        Assert.True(PortalMenuCatalog.IsKnownMenuKey("Finance"));
        Assert.False(PortalMenuCatalog.IsKnownMenuKey("UnknownSensitiveRoute"));
        Assert.False(PortalMenuCatalog.IsKnownMenuKey(string.Empty));
    }
}
