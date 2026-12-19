using Dojo.Domain.Entities;
using Dojo.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Enums;
using Shared.Domain.Pagination;
using Shared.Infrastructure.Extensions;
using Dojo.Domain.Enums;

namespace Dojo.Infrastructure.Persistence.Repositories;

internal sealed class SubscriptionPlanRepository : ISubscriptionPlanRepository
{
    private readonly DojoDbContext _dbContext;

    public SubscriptionPlanRepository(DojoDbContext dbContext)
        => _dbContext = dbContext;

    public async Task<SubscriptionPlan?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _dbContext.SubscriptionPlans
            .FirstOrDefaultAsync(
                p => p.Id == id && p.StatusId != (short)EntityStatusEnum.Deleted,
                cancellationToken);

    public async Task<SubscriptionPlan?> GetByIdWithStudentsAsync(Guid id, CancellationToken cancellationToken = default)
        => await _dbContext.SubscriptionPlans
            .Include(p => p.Students.Where(s => s.StatusId == (short)StudentStatusEnum.Active)
                                    .OrderBy(s => s.LastName).ThenBy(s => s.FirstName))
            .FirstOrDefaultAsync(
                p => p.Id == id && p.StatusId != (short)EntityStatusEnum.Deleted,
                cancellationToken);

    public async Task<PagedResult<SubscriptionPlan>> GetPagedAsync(
        PagedRequest request,
        Guid? branchId = null,
        CancellationToken cancellationToken = default)
    {
        var query = _dbContext.SubscriptionPlans
            .Where(p => p.StatusId != (short)EntityStatusEnum.Deleted);

        if (branchId.HasValue)
            query = query.Where(p => p.BranchId == branchId.Value);

        return await query
            .OrderBy(p => p.Name)
            .ToPagedResultAsync(request, cancellationToken);
    }

    public async Task<bool> ExistsByNameAsync(
        string name,
        Guid branchId,
        Guid? excludeId,
        CancellationToken cancellationToken = default)
        => await _dbContext.SubscriptionPlans.AnyAsync(
            p => p.StatusId == (short)EntityStatusEnum.Active
              && p.BranchId == branchId
              && p.Name == name.Trim()
              && (excludeId == null || p.Id != excludeId.Value),
            cancellationToken);

    public async Task<List<SubscriptionPlan>> GetByIdsAcrossBranchesAsync(
        IEnumerable<Guid> ids, Guid tenantId, CancellationToken cancellationToken = default)
    {
        var list = ids.ToList();
        return await _dbContext.SubscriptionPlans
            .IgnoreQueryFilters()
            .Where(p => list.Contains(p.Id)
                     && p.TenantId == tenantId
                     && p.StatusId != (short)EntityStatusEnum.Deleted)
            .ToListAsync(cancellationToken);
    }

    public async Task<HashSet<string>> GetActiveNamesAsync(Guid branchId, CancellationToken cancellationToken = default)
    {
        var names = await _dbContext.SubscriptionPlans
            .IgnoreQueryFilters()
            .Where(p => p.BranchId == branchId && p.StatusId == (short)EntityStatusEnum.Active)
            .Select(p => p.Name)
            .ToListAsync(cancellationToken);

        return names.ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public void Add(SubscriptionPlan plan)    => _dbContext.SubscriptionPlans.Add(plan);
    public void Update(SubscriptionPlan plan) => _dbContext.SubscriptionPlans.Update(plan);
}
