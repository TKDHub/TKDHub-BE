using Dojo.Application.Dtos.Billing;
using Dojo.Application.Mappings.Billing;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Exceptions;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Billing;

public sealed record GetBillingSettingsQuery(string ActorEmail = "", string ActorName = "") : IQuery<BillingSettingsDto>;

/// <summary>
/// The center's billing settings. Until the owner first saves, the documented defaults apply. They are stored the first
/// time they are read, so the discount reasons have ids that checkout can refer to from the very first sale (the owner's
/// first save then overwrites them).
/// </summary>
internal sealed class GetBillingSettingsQueryHandler : IQueryHandler<GetBillingSettingsQuery, BillingSettingsDto>
{
    private readonly IBillingSettingsRepository _repository;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<GetBillingSettingsQueryHandler> _logger;

    public GetBillingSettingsQueryHandler(
        IBillingSettingsRepository repository, IUnitOfWork unitOfWork, ILogger<GetBillingSettingsQueryHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger     = logger;
    }

    public async Task<Result<BillingSettingsDto>> Handle(GetBillingSettingsQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetBillingSettings: loading");

        var settings = await _repository.GetAsync(cancellationToken);
        if (settings is not null)
        {
            _logger.LogInformation("GetBillingSettings: returned {Reasons} reason(s), {Branches} branch config(s)",
                settings.DiscountReasons.Count, settings.Branches.Count);
            return Result.Success(settings.ToDto());
        }

        _logger.LogInformation("GetBillingSettings: none saved yet — storing the documented defaults");
        var defaults = BillingSettingsMappings.CreateDefaults(request.ActorEmail, request.ActorName);
        _repository.Add(defaults);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Two first reads at once: one of them stored the defaults first, so read theirs.
            _logger.LogInformation("GetBillingSettings: defaults were stored by another request — reading them");
            var stored = await _repository.GetAsync(cancellationToken);
            if (stored is not null)
                return Result.Success(stored.ToDto());

            throw;
        }

        return Result.Success(defaults.ToDto());
    }
}
