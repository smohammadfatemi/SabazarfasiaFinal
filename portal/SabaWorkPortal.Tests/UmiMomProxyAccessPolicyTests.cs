using Microsoft.AspNetCore.Http;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class UmiMomProxyAccessPolicyTests
{
    [Theory]
    [InlineData("independent", true)]
    [InlineData("INDEPENDENT", true)]
    [InlineData("connected", false)]
    [InlineData("", false)]
    public void IndependentModeIsExplicitAndCaseInsensitive(string mode, bool expected)
    {
        var context = new DefaultHttpContext();
        if (mode.Length > 0)
            context.Request.Headers["X-UMI-Data-Mode"] = mode;

        Assert.Equal(expected, UmiMomProxyAccessPolicy.IsIndependentMode(context.Request));
    }

    [Fact]
    public void MissingModeDoesNotBypassPortalAuthentication()
    {
        var context = new DefaultHttpContext();

        Assert.False(UmiMomProxyAccessPolicy.IsIndependentMode(context.Request));
    }
}
