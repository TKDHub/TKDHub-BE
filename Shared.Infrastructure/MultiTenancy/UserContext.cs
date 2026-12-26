using Microsoft.AspNetCore.Http;
using Shared.Application.Contracts;
using Shared.Domain.Enums;
using System.Security.Claims;

namespace Shared.Infrastructure.MultiTenancy;

public sealed class UserContext : IUserContext
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public UserContext(IHttpContextAccessor httpContextAccessor)
        => _httpContextAccessor = httpContextAccessor;

    public bool IsSuperAdmin => HasRole(UserRoleEnum.SuberAdmin) || IsRoot;

    public bool IsRoot => HasRole(UserRoleEnum.Root);

    public Guid? CallerTenantId
        => Guid.TryParse(_httpContextAccessor.HttpContext?.User.FindFirst("TenantId")?.Value, out var id) ? id : null;

    private bool HasRole(UserRoleEnum role)
        => _httpContextAccessor.HttpContext?.User
               .FindAll(ClaimTypes.Role)
               .Any(c => c.Value == ((short)role).ToString())
           ?? false;
}
