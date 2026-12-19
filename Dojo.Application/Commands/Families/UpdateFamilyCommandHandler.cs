using Dojo.Application.Dtos.Families;
using Dojo.Application.Mappings.Families;
using Dojo.Application.Models.Family;
using Dojo.Domain.Constants;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Families;

public sealed record UpdateFamilyCommand(FamilyModel Model) : ICommand<FamilyDto>;

/// <summary>
/// Edits the guardians' details, address and notes once for all siblings (owner, and managers of the family's branch).
/// The family's branch never changes here.
/// </summary>
internal sealed class UpdateFamilyCommandHandler : ICommandHandler<UpdateFamilyCommand, FamilyDto>
{
    private readonly IFamilyRepository _families;
    private readonly IUnitOfWork       _unitOfWork;
    private readonly ILogger<UpdateFamilyCommandHandler> _logger;

    public UpdateFamilyCommandHandler(IFamilyRepository families, IUnitOfWork unitOfWork, ILogger<UpdateFamilyCommandHandler> logger)
    {
        _families   = families;
        _unitOfWork = unitOfWork;
        _logger     = logger;
    }

    public async Task<Result<FamilyDto>> Handle(UpdateFamilyCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("UpdateFamily: starting for family {FamilyId}", request.Model.FamilyId);

        if (request.Model.FamilyId is null)
        {
            _logger.LogInformation("UpdateFamily: rejected — family id missing");
            return Result.Failure<FamilyDto>(FamilyErrors.NotFound);
        }

        if (FamilyRules.Validate(request.Model) is { } problem)
        {
            _logger.LogInformation("UpdateFamily: rejected — {Code}", problem.Code);
            return Result.Failure<FamilyDto>(problem);
        }

        var family = await _families.GetByIdAsync(request.Model.FamilyId.Value, cancellationToken);
        if (family is null)
        {
            _logger.LogInformation("UpdateFamily: family {FamilyId} not found", request.Model.FamilyId);
            return Result.Failure<FamilyDto>(FamilyErrors.NotFound);
        }

        family.ApplyUpdate(request.Model);
        _families.Update(family);

        _logger.LogInformation("UpdateFamily: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("UpdateFamily: succeeded — family {FamilyId} updated", family.Id);
        return Result.Success(family.ToDto(includeStudents: true));
    }
}
