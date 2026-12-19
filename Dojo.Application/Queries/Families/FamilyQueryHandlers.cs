using Dojo.Application.Dtos.Families;
using Dojo.Application.Mappings.Families;
using Dojo.Domain.Constants;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Pagination;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Families;

public sealed record GetFamilyByIdQuery(Guid FamilyId) : IQuery<FamilyDto>;

internal sealed class GetFamilyByIdQueryHandler : IQueryHandler<GetFamilyByIdQuery, FamilyDto>
{
    private readonly IFamilyRepository _families;
    private readonly ILogger<GetFamilyByIdQueryHandler> _logger;

    public GetFamilyByIdQueryHandler(IFamilyRepository families, ILogger<GetFamilyByIdQueryHandler> logger)
    {
        _families = families;
        _logger   = logger;
    }

    public async Task<Result<FamilyDto>> Handle(GetFamilyByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetFamilyById: looking up family {FamilyId}", request.FamilyId);

        var family = await _families.GetByIdAsync(request.FamilyId, cancellationToken);
        if (family is null)
        {
            _logger.LogInformation("GetFamilyById: family {FamilyId} not found", request.FamilyId);
            return Result.Failure<FamilyDto>(FamilyErrors.NotFound);
        }

        return Result.Success(family.ToDto(includeStudents: true));
    }
}

public sealed record GetAllFamiliesQuery(PagedRequest Request) : IQuery<PagedResult<FamilyDto>>;

/// <summary>The Families list. Self-paying families are hidden unless the caller filters on them (docs data-model, <c>selfPaying</c>).</summary>
internal sealed class GetAllFamiliesQueryHandler : IQueryHandler<GetAllFamiliesQuery, PagedResult<FamilyDto>>
{
    private readonly IFamilyRepository _families;
    private readonly IUserContext      _userContext;
    private readonly IBranchContext    _branchContext;
    private readonly ILogger<GetAllFamiliesQueryHandler> _logger;

    public GetAllFamiliesQueryHandler(
        IFamilyRepository families, IUserContext userContext, IBranchContext branchContext, ILogger<GetAllFamiliesQueryHandler> logger)
    {
        _families      = families;
        _userContext   = userContext;
        _branchContext = branchContext;
        _logger        = logger;
    }

    public async Task<Result<PagedResult<FamilyDto>>> Handle(GetAllFamiliesQuery request, CancellationToken cancellationToken)
    {
        var branchId = _userContext.IsSuperAdmin ? (Guid?)null : _branchContext.BranchId;
        _logger.LogInformation("GetAllFamilies: querying page {Page}, branch scope {BranchId}", request.Request.Page, branchId);

        var result = await _families.GetPagedAsync(request.Request, branchId, cancellationToken);

        _logger.LogInformation("GetAllFamilies: returned {Count} of {Total}", result.Items.Count, result.TotalCount);
        return Result.Success(PagedResult<FamilyDto>.Create(
            result.Items.Select(f => f.ToDto()).ToList(), result.TotalCount, result.Page, result.PageSize));
    }
}

public sealed record FindFamiliesByPhoneQuery(string Phone) : IQuery<List<FamilyDto>>;

/// <summary>
/// "Registering a second brother starts by finding the family by phone, so the same family is never created twice."
/// </summary>
internal sealed class FindFamiliesByPhoneQueryHandler : IQueryHandler<FindFamiliesByPhoneQuery, List<FamilyDto>>
{
    private readonly IFamilyRepository _families;
    private readonly IUserContext      _userContext;
    private readonly IBranchContext    _branchContext;
    private readonly ILogger<FindFamiliesByPhoneQueryHandler> _logger;

    public FindFamiliesByPhoneQueryHandler(
        IFamilyRepository families, IUserContext userContext, IBranchContext branchContext, ILogger<FindFamiliesByPhoneQueryHandler> logger)
    {
        _families      = families;
        _userContext   = userContext;
        _branchContext = branchContext;
        _logger        = logger;
    }

    public async Task<Result<List<FamilyDto>>> Handle(FindFamiliesByPhoneQuery request, CancellationToken cancellationToken)
    {
        var phone = PhoneNumbers.Normalize(request.Phone);
        if (!PhoneNumbers.IsValid(phone))
        {
            _logger.LogInformation("FindFamiliesByPhone: rejected — phone not usable");
            return Result.Failure<List<FamilyDto>>(FamilyErrors.PhoneInvalid);
        }

        var branchId = _userContext.IsSuperAdmin ? (Guid?)null : _branchContext.BranchId;
        _logger.LogInformation("FindFamiliesByPhone: looking up, branch scope {BranchId}", branchId);

        var families = await _families.FindByPhoneAsync(phone, branchId, cancellationToken);

        _logger.LogInformation("FindFamiliesByPhone: found {Count} family(ies)", families.Count);
        return Result.Success(families.Select(f => f.ToDto(includeStudents: true)).ToList());
    }
}
