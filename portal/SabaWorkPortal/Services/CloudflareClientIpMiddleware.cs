using System.Net;

namespace SabaWorkPortal.Services;

/// <summary>
/// Trusts Cloudflare's client-IP header only when the TCP peer is the local
/// Portal origin process. Headers from LAN clients are never trusted.
/// </summary>
public sealed class CloudflareClientIpMiddleware(RequestDelegate next)
{
    private static readonly IPAddress PortalOriginAddress = IPAddress.Parse("192.168.10.10");

    public async Task InvokeAsync(HttpContext context)
    {
        var remote = context.Connection.RemoteIpAddress;
        var header = context.Request.Headers["CF-Connecting-IP"].ToString();
        var resolved = ResolveClientIp(remote, header);
        if (resolved is not null && !Equals(resolved, remote))
            context.Connection.RemoteIpAddress = resolved;

        await next(context);
    }

    public static IPAddress? ResolveClientIp(IPAddress? remoteAddress, string? cloudflareHeader)
    {
        if (remoteAddress is null || !IsTrustedOrigin(remoteAddress)
            || string.IsNullOrWhiteSpace(cloudflareHeader)
            || cloudflareHeader.Contains(','))
            return remoteAddress;

        if (!IPAddress.TryParse(cloudflareHeader.Trim(), out var clientAddress))
            return remoteAddress;

        if (IPAddress.IsLoopback(clientAddress) || clientAddress.Equals(IPAddress.Any)
            || clientAddress.Equals(IPAddress.IPv6Any))
            return remoteAddress;

        return clientAddress.IsIPv4MappedToIPv6 ? clientAddress.MapToIPv4() : clientAddress;
    }

    private static bool IsTrustedOrigin(IPAddress address)
    {
        if (IPAddress.IsLoopback(address)) return true;
        var normalized = address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address;
        return normalized.Equals(PortalOriginAddress);
    }
}