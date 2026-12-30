using System.Net;
using Microsoft.AspNetCore.Http;

namespace Shared.Infrastructure.Extensions;

public static class ClientIpExtensions
{
    // Loopback and the private ranges: where our own reverse proxy connects from.
    private static readonly IPNetwork[] ProxyNetworks =
    [
        IPNetwork.Parse("127.0.0.0/8"),
        IPNetwork.Parse("10.0.0.0/8"),
        IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.168.0.0/16"),
        IPNetwork.Parse("::1/128"),
        IPNetwork.Parse("fc00::/7")
    ];

    /// <summary>
    /// The caller's own address. Behind the reverse proxy the connection comes from the proxy, which
    /// appends the real address to X-Forwarded-For. Only that last entry is read, and only when the
    /// connection is from a private network, so a caller cannot choose their own address.
    /// The request is left unchanged.
    /// </summary>
    public static IPAddress? GetClientIp(this HttpContext context)
    {
        var remote = Normalize(context.Connection.RemoteIpAddress);
        if (remote is null || !ProxyNetworks.Any(network => network.Contains(remote)))
            return remote;

        var forwarded = context.Request.Headers["X-Forwarded-For"].ToString();
        var last = forwarded[(forwarded.LastIndexOf(',') + 1)..].Trim();

        return IPAddress.TryParse(last, out var client) ? Normalize(client) : remote;
    }

    private static IPAddress? Normalize(IPAddress? address)
        => address is { IsIPv4MappedToIPv6: true } ? address.MapToIPv4() : address;
}
