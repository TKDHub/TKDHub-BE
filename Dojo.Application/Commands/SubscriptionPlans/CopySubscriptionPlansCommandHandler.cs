using Dojo.Application.Dtos.SubscriptionPlans;
using Dojo.Application.Mappings.SubscriptionPlans;
using Dojo.Application.Models.SubscriptionPlan;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.SubscriptionPlans;

public sealed record CopySubscriptionPlansCommand(CopyPlansModel Model, Guid TenantId) : ICommand<List<SubscriptionPlanDto>>;

/// <summary>
/// "Copy plans from another branch" (docs §2). Each copy is independent: changing a price in one branch never touches
/// another. Copies keep a shared <c>CopiedFromPlanId</c>. Owner only (the controller enforces it).
/// </summary>
internal sealed class CopySubscriptionPlansCommandHandler : ICommandHandler<CopySubscriptionPlansCommand, List<SubscriptionPlanDto>>
{
    private readonly ISubscriptionPlanRepository _repository;
    private readonly IBranchService              _branchService;
    private readonly IUnitOfWork                 _unitOfWork;
    private readonly ILogger<CopySubscriptionPlansCommandHandler> _logger;

    public CopySubscriptionPlansCommandHandler(
        ISubscriptionPlanRepository repository,
        IBranchService branchService,
        IUnitOfWork unitOfWork,
        ILogger<CopySubscriptionPlansCommandHandler> logger)
    {
        _repository    = repository;
        _branchService = branchService;
        _unitOfWork    = unitOfWork;
        _logger        = logger;
    }

    public async Task<Result<List<SubscriptionPlanDto>>> Handle(CopySubscriptionPlansCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var planIds   = model.PlanIds.Where(i => i != Guid.Empty).Distinct().ToList();
        var branchIds = model.TargetBranchIds.Where(i => i != Guid.Empty).Distinct().ToList();

        _logger.LogInformation("CopySubscriptionPlans: starting — {Plans} plan(s) into {Branches} branch(es)", planIds.Count, branchIds.Count);

        if (planIds.Count == 0 || branchIds.Count == 0)
        {
            _logger.LogInformation("CopySubscriptionPlans: rejected — nothing to copy");
            return Result.Failure<List<SubscriptionPlanDto>>(SubscriptionPlanErrors.CopyNothing);
        }

        var sources = await _repository.GetByIdsAcrossBranchesAsync(planIds, request.TenantId, cancellationToken);
        if (sources.Count != planIds.Count)
        {
            _logger.LogInformation("CopySubscriptionPlans: only {Found} of {Requested} plan(s) found", sources.Count, planIds.Count);
            return Result.Failure<List<SubscriptionPlanDto>>(SubscriptionPlanErrors.NotFound);
        }

        var created = new List<(SubscriptionPlan Plan, string Currency)>();

        foreach (var branchId in branchIds)
        {
            var branch = await _branchService.GetBranchAsync(branchId, cancellationToken);
            if (branch is null)
            {
                _logger.LogInformation("CopySubscriptionPlans: branch {BranchId} not found", branchId);
                return Result.Failure<List<SubscriptionPlanDto>>(SubscriptionPlanErrors.BranchNotFound);
            }

            if (branch.TenantId != request.TenantId)
            {
                _logger.LogInformation("CopySubscriptionPlans: branch {BranchId} tenant mismatch", branchId);
                return Result.Failure<List<SubscriptionPlanDto>>(SubscriptionPlanErrors.TenantBranchMismatch);
            }

            var taken = await _repository.GetActiveNamesAsync(branchId, cancellationToken);

            foreach (var source in sources)
            {
                if (source.BranchId == branchId)
                {
                    _logger.LogInformation("CopySubscriptionPlans: plan {PlanId} is already in branch {BranchId}", source.Id, branchId);
                    return Result.Failure<List<SubscriptionPlanDto>>(SubscriptionPlanErrors.CopySameBranch);
                }

                // Archived plans can be copied too; the copy starts active.
                if (taken.Contains(source.Name))
                {
                    _logger.LogInformation("CopySubscriptionPlans: name {Name} already exists in branch {BranchId}", source.Name, branchId);
                    return Result.Failure<List<SubscriptionPlanDto>>(SubscriptionPlanErrors.NameAlreadyExists);
                }

                var copy = source.CopyTo(branchId, model.CreatedByEmail, model.CreatedByName);
                _repository.Add(copy);
                taken.Add(copy.Name);
                created.Add((copy, branch.Currency ?? "N/A"));
            }
        }

        _logger.LogInformation("CopySubscriptionPlans: saving {Count} copy(ies)", created.Count);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("CopySubscriptionPlans: succeeded");
        return Result.Success(created.Select(c => c.Plan.ToDto(c.Currency)).ToList());
    }
}
