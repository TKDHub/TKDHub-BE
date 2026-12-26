namespace Shared.Application.Contracts
{
    public interface ITenantContext
    {
        Guid TenantId { get; }
        string TenantName { get; }
        bool IsMultiTenant { get; }

        /// <summary>The caller is a platform Root user.</summary>
        bool IsRoot { get; }

        /// <summary>
        /// The caller is Root and did not pick a tenant to act in (no <c>X-Tenant-Id</c> header): tenant
        /// filters are lifted so every tenant's data is visible.
        /// </summary>
        bool SeesAllTenants { get; }
    }
}
