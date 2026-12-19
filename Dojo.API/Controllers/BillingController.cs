using Dojo.API.Filters;
using Dojo.Application.Commands.Billing;
using Dojo.Application.Dtos.Billing;
using Dojo.Application.Models.Billing;
using Dojo.Application.Queries.Billing;
using Dojo.Application.Queries.Finance;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Domain.Pagination;

namespace Dojo.API.Controllers;

/// <summary>The center's billing settings (docs §10, <c>config/billing</c>) and the audit log.</summary>
[Authorize]
[Route("api/billing")]
public class BillingController(ISender sender) : BaseApiController
{
    /// <summary>
    /// Billing settings: currency, registration fee, discount limits, grace and due days, discount reasons and each
    /// branch's invoice prefix and default bus fee. Owner and manager can read them; defaults are stored on first read.
    /// </summary>
    [HttpGet("settings")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(BillingSettingsDto), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetSettings(CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetBillingSettingsQuery(GetUserEmailFromClaims(), GetUserNameFromClaims()), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>Saves the billing settings. Owner only.</summary>
    [HttpPut("settings")]
    [RequireSuperAdmin]
    [ProducesResponseType(typeof(BillingSettingsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> UpdateSettings([FromBody] BillingSettingsModel model, CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new UpdateBillingSettingsCommand(model), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>The audit log: voids, discount overrides, price changes, rank corrections… Owner only.</summary>
    [HttpPost("audit-log/search")]
    [RequireSuperAdmin]
    [ProducesResponseType(typeof(PagedResult<AuditLogDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> SearchAuditLog([FromBody] PagedRequest request, CancellationToken cancellationToken = default)
    {
        var result = await sender.Send(new GetAuditLogQuery(request), cancellationToken);
        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }
}
