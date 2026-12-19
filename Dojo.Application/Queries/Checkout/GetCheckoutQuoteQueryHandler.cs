using Dojo.Application.Dtos.Checkout;
using Dojo.Application.Mappings.Checkout;
using Dojo.Application.Models.Checkout;
using Dojo.Application.Services.Checkout;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Checkout;

public sealed record GetCheckoutQuoteQuery(CheckoutModel Model, Guid BranchId, Guid TenantId, string ActorEmail, string ActorName)
    : IQuery<CheckoutQuoteDto>;

/// <summary>
/// Prices a checkout live (docs §10): each child's dates, the family discount, the seller's discount limit, the bus and
/// the registration fee. Saves nothing and uses no invoice number. A line that cannot be sold is returned with its
/// <c>issues</c> instead of failing the request, so the screen can show what to fix.
/// </summary>
internal sealed class GetCheckoutQuoteQueryHandler : IQueryHandler<GetCheckoutQuoteQuery, CheckoutQuoteDto>
{
    private readonly CheckoutPlanner _planner;
    private readonly IUserContext    _userContext;
    private readonly TimeProvider    _time;
    private readonly ILogger<GetCheckoutQuoteQueryHandler> _logger;

    public GetCheckoutQuoteQueryHandler(
        CheckoutPlanner planner, IUserContext userContext, TimeProvider time, ILogger<GetCheckoutQuoteQueryHandler> logger)
    {
        _planner     = planner;
        _userContext = userContext;
        _time        = time;
        _logger      = logger;
    }

    public async Task<Result<CheckoutQuoteDto>> Handle(GetCheckoutQuoteQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetCheckoutQuote: pricing {Lines} line(s) for family {FamilyId}", request.Model.Lines.Count, request.Model.FamilyId);

        var context = new CheckoutContext(
            request.BranchId, request.TenantId, _userContext.IsSuperAdmin, BusinessClock.Today(_time),
            request.ActorEmail, request.ActorName);

        var plan = await _planner.PlanAsync(request.Model, context, persistDefaultSettings: false, cancellationToken);
        if (plan.IsFailure)
        {
            _logger.LogInformation("GetCheckoutQuote: rejected — {Code}", plan.Error.Code);
            return Result.Failure<CheckoutQuoteDto>(plan.Error);
        }

        _logger.LogInformation("GetCheckoutQuote: priced — total {Total}, valid {Valid}", plan.Value.Quote.Total, plan.Value.Quote.IsValid);
        return Result.Success(plan.Value.ToDto());
    }
}
