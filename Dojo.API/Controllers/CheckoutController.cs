using Dojo.API.Filters;
using Dojo.Application.Commands.Checkout;
using Dojo.Application.Dtos.Checkout;
using Dojo.Application.Models.Checkout;
using Dojo.Application.Queries.Checkout;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Shared.Application.Contracts;

namespace Dojo.API.Controllers;

/// <summary>The checkout (docs §10): the live quote while the cashier edits, and Confirm that saves everything at once.</summary>
[Authorize]
[Route("api/[controller]")]
public class CheckoutController(ISender sender, IBranchContext branchContext, ITenantContext tenantContext) : BaseApiController
{
    /// <summary>
    /// Prices the checkout live: each child's dates, family discount, discount limit, bus fee and registration fee.
    /// Saves nothing. A line that cannot be sold comes back with its <c>issues</c> instead of an error.
    /// </summary>
    [HttpPost("quote")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(CheckoutQuoteDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Quote([FromBody] CheckoutModel model, CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(
            new GetCheckoutQuoteQuery(model, branchContext.BranchId, tenantContext.TenantId, model.CreatedByEmail, model.CreatedByName),
            cancellationToken);

        return result.IsFailure ? ToProblem(result.Error) : Ok(result.Value);
    }

    /// <summary>
    /// Confirms the checkout: subscriptions, the numbered invoice, the payment if any, each student's summary, in one
    /// transaction. Send <c>checkoutId</c> (a GUID you generate once per screen) so pressing Confirm twice saves once.
    /// </summary>
    [HttpPost("confirm")]
    [RequireSuperAdminOrBranchAdmin]
    [ProducesResponseType(typeof(CheckoutResultDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(CheckoutResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Confirm([FromBody] CheckoutModel model, CancellationToken cancellationToken = default)
    {
        model = model with { CreatedByEmail = GetUserEmailFromClaims(), CreatedByName = GetUserNameFromClaims() };

        var result = await sender.Send(new ConfirmCheckoutCommand(model, branchContext.BranchId, tenantContext.TenantId), cancellationToken);
        if (result.IsFailure)
            return ToProblem(result.Error);

        return result.Value.AlreadySaved ? Ok(result.Value) : StatusCode(StatusCodes.Status201Created, result.Value);
    }
}
