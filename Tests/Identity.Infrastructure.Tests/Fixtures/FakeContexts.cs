using Microsoft.AspNetCore.Http;
using Shared.Application.Contracts;

namespace Identity.Infrastructure.Tests.Fixtures;

internal sealed class FakeTenantContext(Guid tenantId, bool root = false) : ITenantContext
{
    public Guid TenantId { get; } = tenantId;
    public string TenantName { get; } = "Test Tenant";
    public bool IsMultiTenant { get; } = true;
    public bool IsRoot { get; } = root;
    public bool SeesAllTenants { get; } = root;
}

internal sealed class FakeHttpContextAccessor : IHttpContextAccessor
{
    public HttpContext? HttpContext { get; set; }
}
