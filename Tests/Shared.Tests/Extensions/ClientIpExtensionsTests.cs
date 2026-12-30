using System.Net;
using Microsoft.AspNetCore.Http;
using Shared.Infrastructure.Extensions;

namespace Shared.Tests.Extensions;

public class ClientIpExtensionsTests
{
    private static HttpContext Request(string remote, string? forwardedFor = null)
    {
        var context = new DefaultHttpContext();
        context.Connection.RemoteIpAddress = IPAddress.Parse(remote);
        if (forwardedFor is not null)
            context.Request.Headers["X-Forwarded-For"] = forwardedFor;
        return context;
    }

    [Theory]
    // behind the proxy: the address the proxy added
    [InlineData("172.18.0.5", "203.0.113.7", "203.0.113.7")]
    [InlineData("::ffff:172.18.0.5", "203.0.113.7", "203.0.113.7")]
    // a caller's own made-up entries come before it and are ignored
    [InlineData("172.18.0.5", "1.2.3.4, 203.0.113.7", "203.0.113.7")]
    // no header, or not an address: the connection itself
    [InlineData("172.18.0.5", null, "172.18.0.5")]
    [InlineData("172.18.0.5", "unknown", "172.18.0.5")]
    // a direct public caller cannot pretend to be someone else
    [InlineData("198.51.100.9", "203.0.113.7", "198.51.100.9")]
    public void GetClientIp_ReturnsTheRealCaller(string remote, string? forwardedFor, string expected)
    {
        var context = Request(remote, forwardedFor);

        Assert.Equal(IPAddress.Parse(expected), context.GetClientIp());
        // the header stays: the internal-only routes depend on it
        Assert.Equal(forwardedFor ?? string.Empty, context.Request.Headers["X-Forwarded-For"].ToString());
    }
}
