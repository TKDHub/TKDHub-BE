using Dojo.Domain.Entities;
using Shared.Domain.Pagination;

namespace Dojo.Domain.Repositories;

public interface ISubscriptionPlanRepository
{
    Task<SubscriptionPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<SubscriptionPlan?> GetByIdWithStudentsAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<SubscriptionPlan>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);
    Task<bool> ExistsByNameAsync(string name, Guid branchId, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Plans by id from ANY branch of the tenant (the branch scoping of the request is ignored, the tenant's is not).
    /// Used to copy plans from one branch into others.
    /// </summary>
    Task<List<SubscriptionPlan>> GetByIdsAcrossBranchesAsync(IEnumerable<Guid> ids, Guid tenantId, CancellationToken cancellationToken = default);

    /// <summary>Active and archived names already taken in a branch (used to refuse a copy that would duplicate a name).</summary>
    Task<HashSet<string>> GetActiveNamesAsync(Guid branchId, CancellationToken cancellationToken = default);
    void Add(SubscriptionPlan plan);
    void Update(SubscriptionPlan plan);
}
