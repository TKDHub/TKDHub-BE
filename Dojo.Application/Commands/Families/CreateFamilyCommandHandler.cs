using Dojo.Application.Dtos.Families;
using Dojo.Application.Mappings.Families;
using Dojo.Application.Models.Family;
using Dojo.Domain.Constants;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Families;

public sealed record CreateFamilyCommand(FamilyModel Model, Guid BranchId, Guid TenantId) : ICommand<FamilyDto>;

internal sealed class CreateFamilyCommandHandler : ICommandHandler<CreateFamilyCommand, FamilyDto>
{
    private readonly IFamilyRepository _families;
    private readonly IBranchService    _branchService;
    private readonly IUnitOfWork       _unitOfWork;
    private readonly ILogger<CreateFamilyCommandHandler> _logger;

    public CreateFamilyCommandHandler(
        IFamilyRepository families,
        IBranchService branchService,
        IUnitOfWork unitOfWork,
        ILogger<CreateFamilyCommandHandler> logger)
    {
        _families      = families;
        _branchService = branchService;
        _unitOfWork    = unitOfWork;
        _logger        = logger;
    }

    public async Task<Result<FamilyDto>> Handle(CreateFamilyCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("CreateFamily: starting for branch {BranchId}", request.BranchId);

        if (request.BranchId == Guid.Empty)
        {
            _logger.LogInformation("CreateFamily: rejected — branch id was empty");
            return Result.Failure<FamilyDto>(FamilyErrors.BranchRequired);
        }

        if (FamilyRules.Validate(request.Model) is { } problem)
        {
            _logger.LogInformation("CreateFamily: rejected — {Code}", problem.Code);
            return Result.Failure<FamilyDto>(problem);
        }

        var branch = await _branchService.GetBranchAsync(request.BranchId, cancellationToken);
        if (branch is null || branch.TenantId != request.TenantId)
        {
            _logger.LogInformation("CreateFamily: branch {BranchId} not found for the tenant", request.BranchId);
            return Result.Failure<FamilyDto>(FamilyErrors.BranchRequired);
        }

        var family = request.Model.ToEntity(request.BranchId, request.TenantId);
        _families.Add(family);

        _logger.LogInformation("CreateFamily: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("CreateFamily: succeeded — family {FamilyId} created", family.Id);
        return Result.Success(family.ToDto(includeStudents: true));
    }
}
