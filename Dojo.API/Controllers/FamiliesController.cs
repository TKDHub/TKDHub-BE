using Dojo.API.Filters;
using Dojo.Application.Commands.Families;
using Dojo.Application.Dtos.Families;
using Dojo.Application.Models.Family;
using Dojo.Application.Queries.Families;
using Dojo.Application.Queries.Finance;
using Dojo.Application.Dtos.Finance;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;
using Shared.Domain.Pagination;

namespace Dojo.API.Controllers;

[Authorize]
[Route("api/[controller]")]
public class FamiliesController(ISender sender, IBranchContext branchContext, ITenantContext tenantContext) : BaseApiController
{
    /// <summary>The Families list. Self-paying families are hidden unless the filter asks for them.</summary>
    [HttpPost("search")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(PagedResult<FamilyDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> SearchFamilies([FromBody] PagedRequest request, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAllFamiliesQuery(request), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>A family with its guardians and children.</summary>
    [HttpGet("{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(FamilyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFamilyById(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetFamilyByIdQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Registering a second brother starts here: find the family by a guardian's phone so it is never created twice.</summary>
    [HttpGet("by-phone")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(List<FamilyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> FindByPhone([FromQuery] string phone, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new FindFamiliesByPhoneQuery(phone), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>What the family still owes: open invoices, oldest due date first.</summary>
    [HttpGet("{id:guid}/balance")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(FamilyBalanceDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFamilyBalance(Guid id, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetFamilyBalanceQuery(id), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    [HttpPost]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(FamilyDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> CreateFamily([FromBody] FamilyModel model, CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new CreateFamilyCommand(model, branchContext.BranchId, tenantContext.TenantId), cancellationToken);
        return result.IsFailure
            ? ToProblem(result.Error)
            : CreatedAtAction(nameof(GetFamilyById), new { id = result.Value.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(FamilyDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> UpdateFamily(Guid id, [FromBody] FamilyModel model, CancellationToken cancellationToken = default)
    {
        model = model with { FamilyId = id, ModifiedByEmail = GetUserEmailFromClaims(), ModifiedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new UpdateFamilyCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }
}
