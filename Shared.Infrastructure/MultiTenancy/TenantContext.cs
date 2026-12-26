using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Shared.Application.Contracts;
using Shared.Domain.Enums;

namespace Shared.Infrastructure.MultiTenancy
{
    public sealed class TenantContext : ITenantContext
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public TenantContext(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public bool IsRoot
            => _httpContextAccessor.HttpContext?.User
                   .FindAll(ClaimTypes.Role)
                   .Any(c => c.Value == ((short)UserRoleEnum.Root).ToString())
               ?? false;

        /// <summary>Root acts inside one tenant only when it names it with the X-Tenant-Id header.</summary>
        private Guid? ActingTenantId
        {
            get
            {
                if (!IsRoot) return null;
                var header = _httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();
                return Guid.TryParse(header, out var id) && id != Guid.Empty ? id : null;
            }
        }

        public bool SeesAllTenants => IsRoot && ActingTenantId is null;

        public Guid TenantId
        {
            get
            {
                if (ActingTenantId is { } acting)
                    return acting;

                // Extract from JWT token
                var tenantIdClaim = _httpContextAccessor.HttpContext?.User.FindFirst("TenantId")?.Value;

                if (Guid.TryParse(tenantIdClaim, out var tenantId))
                {
                    return tenantId;
                }

                // Fallback: Check header (for service-to-service calls)
                var headerTenantId = _httpContextAccessor.HttpContext?.Request.Headers["X-Tenant-Id"].FirstOrDefault();

                if (Guid.TryParse(headerTenantId, out var headerTenant))
                {
                    return headerTenant;
                }

                return Guid.Empty;
            }
        }

        public string TenantName => _httpContextAccessor.HttpContext?.User.FindFirst("TenantName")?.Value ?? "Unknown";

        public bool IsMultiTenant => TenantId != Guid.Empty;
    }
}