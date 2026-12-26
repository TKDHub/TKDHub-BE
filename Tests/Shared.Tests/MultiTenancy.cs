using Microsoft.AspNetCore.Http;
using Shared.Infrastructure.MultiTenancy;
using System.Security.Claims;

namespace Shared.Tests;

public class RootContextTests
{
    private static IHttpContextAccessor As(string roles, string? tenant = null, string? actingHeader = null)
    {
        var ctx = new DefaultHttpContext();
        var claims = roles.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(r => new Claim(ClaimTypes.Role, r)).ToList();
        if (tenant is not null) claims.Add(new Claim("TenantId", tenant));
        ctx.User = new ClaimsPrincipal(new ClaimsIdentity(claims, "test"));
        if (actingHeader is not null) ctx.Request.Headers["X-Tenant-Id"] = actingHeader;
        return new HttpContextAccessor { HttpContext = ctx };
    }

    [Fact]
    public void Root_IsAlsoASuperAdmin()
    {
        var user = new UserContext(As("5"));
        Assert.True(user.IsRoot);
        Assert.True(user.IsSuperAdmin);
    }

    [Fact]
    public void Owner_IsNotRoot()
    {
        var user = new UserContext(As("1"));
        Assert.True(user.IsSuperAdmin);
        Assert.False(user.IsRoot);
    }

    [Fact]
    public void Root_WithoutActingTenant_SeesAllTenants()
    {
        var own = Guid.NewGuid().ToString();
        var t = new TenantContext(As("5", own));
        Assert.True(t.SeesAllTenants);
        Assert.Equal(Guid.Parse(own), t.TenantId);
    }

    [Fact]
    public void Root_WithActingTenantHeader_ActsInThatTenantOnly()
    {
        var acting = Guid.NewGuid();
        var t = new TenantContext(As("5", Guid.NewGuid().ToString(), acting.ToString()));
        Assert.False(t.SeesAllTenants);
        Assert.Equal(acting, t.TenantId);
    }

    [Fact]
    public void Owner_CannotSwitchTenantWithTheHeader()
    {
        var own = Guid.NewGuid();
        var t = new TenantContext(As("1", own.ToString(), Guid.NewGuid().ToString()));
        Assert.False(t.IsRoot);
        Assert.False(t.SeesAllTenants);
        Assert.Equal(own, t.TenantId);
    }
}
