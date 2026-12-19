using System.Net;
using SabaWorkPortal.Services;
using Xunit;

namespace SabaWorkPortal.Tests;

public sealed class CloudflareClientIpMiddlewareTests
{
    [Fact]
    public void UsesCloudflareClientIpWhenOriginPeerIsPortalServer()
    {
        var resolved = CloudflareClientIpMiddleware.ResolveClientIp(
            IPAddress.Parse("192.168.10.10"), "203.0.113.7");

        Assert.Equal(IPAddress.Parse("203.0.113.7"), resolved);
    }

    [Fact]
    public void IgnoresSpoofedCloudflareHeaderFromLanClient()
    {
        var resolved = CloudflareClientIpMiddleware.ResolveClientIp(
            IPAddress.Parse("192.168.10.5"), "203.0.113.7");

        Assert.Equal(IPAddress.Parse("192.168.10.5"), resolved);
    }

    [Fact]
    public void SupportsIpv6ClientAddressFromTrustedOrigin()
    {
        var resolved = CloudflareClientIpMiddleware.ResolveClientIp(
            IPAddress.Loopback, "2001:db8::7");

        Assert.Equal(IPAddress.Parse("2001:db8::7"), resolved);
    }

    [Fact]
    public void RejectsCommaSeparatedOrInvalidForwardingValues()
    {
        var remote = IPAddress.Parse("192.168.10.10");

        Assert.Equal(remote, CloudflareClientIpMiddleware.ResolveClientIp(remote, "203.0.113.7, 198.51.100.8"));
        Assert.Equal(remote, CloudflareClientIpMiddleware.ResolveClientIp(remote, "not-an-ip"));
    }
}