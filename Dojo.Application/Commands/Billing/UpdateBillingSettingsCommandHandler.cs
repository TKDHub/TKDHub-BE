using System.Text.RegularExpressions;
using Dojo.Application.Dtos.Billing;
using Dojo.Application.Mappings.Billing;
using Dojo.Application.Models.Billing;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Billing;

public sealed record UpdateBillingSettingsCommand(BillingSettingsModel Model) : ICommand<BillingSettingsDto>;

/// <summary>
/// Owner only (the controller enforces it). Validates the limits of docs §11 and saves the whole document.
/// </summary>
internal sealed partial class UpdateBillingSettingsCommandHandler : ICommandHandler<UpdateBillingSettingsCommand, BillingSettingsDto>
{
    private const int MaxReasons   = 30;
    private const int MaxFeeFils   = 99_999_999; // 99,999.999 in fils

    [GeneratedRegex("^[A-Za-z][A-Za-z0-9]{1,5}$")]
    private static partial Regex PrefixPattern();

    private readonly IBillingSettingsRepository _repository;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<UpdateBillingSettingsCommandHandler> _logger;

    public UpdateBillingSettingsCommandHandler(
        IBillingSettingsRepository repository,
        IUnitOfWork unitOfWork,
        ILogger<UpdateBillingSettingsCommandHandler> logger)
    {
        _repository = repository;
        _unitOfWork = unitOfWork;
        _logger     = logger;
    }

    public async Task<Result<BillingSettingsDto>> Handle(UpdateBillingSettingsCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("UpdateBillingSettings: starting");

        if (!IsCurrency(model.Currency))
            return Fail("currency invalid", BillingSettingsErrors.CurrencyInvalid);

        if (model.RegistrationFee < 0 || model.RegistrationFee * 1000m > MaxFeeFils)
            return Fail("registration fee out of range", BillingSettingsErrors.RegistrationFeeInvalid);

        if (model.ManagerDiscountCapPercent is < 0 or > 100)
            return Fail("manager cap out of range", BillingSettingsErrors.ManagerCapInvalid);

        if (model.FrontDeskDiscountCapPercent is < 0 or > 100)
            return Fail("front desk cap out of range", BillingSettingsErrors.FrontDeskCapInvalid);

        if (model.RenewalReminderDays is < 0 or > 60 || model.GraceDays is < 0 or > 60 || model.InvoiceDueDays is < 0 or > 90)
            return Fail("days out of range", BillingSettingsErrors.DaysInvalid);

        var settings = await _repository.GetAsync(cancellationToken);
        var isNew    = settings is null;

        settings ??= new BillingSettings
        {
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.CreatedByEmail,
            CreatedByName  = model.CreatedByName,
            StatusId       = (short)EntityStatusEnum.Active
        };

        // ── Discount reasons: merge by id; a reason that is not listed is left as it was ───────────
        var error = MergeReasons(settings, model);
        if (error is not null)
        {
            _logger.LogInformation("UpdateBillingSettings: rejected — {Code}", error.Code);
            return Result.Failure<BillingSettingsDto>(error);
        }

        // ── Per-branch options ──────────────────────────────────────────────────────────────────────
        error = MergeBranches(settings, model);
        if (error is not null)
        {
            _logger.LogInformation("UpdateBillingSettings: rejected — {Code}", error.Code);
            return Result.Failure<BillingSettingsDto>(error);
        }

        settings.Currency                      = model.Currency.Trim().ToUpperInvariant();
        settings.RegistrationFee               = model.RegistrationFee;
        settings.ChargeRegistrationFeeOnRejoin = model.ChargeRegistrationFeeOnRejoin;
        settings.RenewalReminderDays           = model.RenewalReminderDays;
        settings.GraceDays                     = model.GraceDays;
        settings.InvoiceDueDays                = model.InvoiceDueDays;
        settings.ManagerDiscountCapPercent     = model.ManagerDiscountCapPercent;
        settings.FrontDeskDiscountCapPercent   = model.FrontDeskDiscountCapPercent;

        if (isNew)
        {
            _logger.LogInformation("UpdateBillingSettings: first save — adding the settings document");
            _repository.Add(settings);
        }
        else
        {
            settings.ModifiedOn      = DateTimeOffset.UtcNow;
            settings.ModifiedByEmail = model.CreatedByEmail;
            settings.ModifiedByName  = model.CreatedByName;
            _repository.Update(settings);
        }

        _logger.LogInformation("UpdateBillingSettings: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("UpdateBillingSettings: succeeded");
        return Result.Success(settings.ToDto());
    }

    private static Error? MergeReasons(BillingSettings settings, BillingSettingsModel model)
    {
        foreach (var incoming in model.DiscountReasons)
        {
            var name = incoming.Name?.Trim() ?? string.Empty;
            if (name.Length is 0 or > 40)
                return BillingSettingsErrors.ReasonNameRequired;

            if (incoming.DefaultValue is not null || incoming.DefaultType is not null)
            {
                if (incoming.DefaultType is null || incoming.DefaultValue is null)
                    return BillingSettingsErrors.ReasonValueInvalid;

                var valid = incoming.DefaultType == DiscountTypeEnum.Percentage
                    ? incoming.DefaultValue is >= 1 and <= 100
                    : incoming.DefaultValue > 0;

                if (!valid)
                    return BillingSettingsErrors.ReasonValueInvalid;
            }

            DiscountReason? reason = incoming.Id is { } id
                ? settings.DiscountReasons.FirstOrDefault(r => r.Id == id)
                : null;

            if (reason is null)
            {
                reason = new DiscountReason
                {
                    CreatedOn      = DateTimeOffset.UtcNow,
                    CreatedByEmail = model.CreatedByEmail,
                    CreatedByName  = model.CreatedByName,
                    StatusId       = (short)EntityStatusEnum.Active
                };
                settings.DiscountReasons.Add(reason);
            }
            else
            {
                reason.ModifiedOn      = DateTimeOffset.UtcNow;
                reason.ModifiedByEmail = model.CreatedByEmail;
                reason.ModifiedByName  = model.CreatedByName;
            }

            reason.Name                = name;
            reason.DefaultType         = incoming.DefaultType;
            reason.DefaultValue        = incoming.DefaultValue;
            reason.StaffCanChangeValue = incoming.StaffCanChangeValue;
            reason.NoteRequired        = incoming.NoteRequired;
            reason.IsFamily            = incoming.IsFamily;
            reason.SortOrder           = incoming.Order;
            reason.StatusId            = incoming.Archived ? (short)EntityStatusEnum.Inactive : (short)EntityStatusEnum.Active;
        }

        if (settings.DiscountReasons.Count > MaxReasons)
            return BillingSettingsErrors.TooManyReasons;

        // Names are unique, archived ones too.
        var names = settings.DiscountReasons.Select(r => r.Name.Trim().ToLowerInvariant()).ToList();
        if (names.Count != names.Distinct().Count())
            return BillingSettingsErrors.ReasonNameDuplicate;

        // Exactly one reason is the family discount, and it cannot be archived.
        var family = settings.DiscountReasons.Where(r => r.IsFamily).ToList();
        if (family.Count != 1 || family[0].StatusId != (short)EntityStatusEnum.Active)
            return BillingSettingsErrors.FamilyReasonRequired;

        return null;
    }

    private static Error? MergeBranches(BillingSettings settings, BillingSettingsModel model)
    {
        foreach (var incoming in model.Branches)
        {
            if (incoming.BranchId == Guid.Empty)
                return BillingSettingsErrors.BranchNotFound;

            string? prefix = null;
            if (!string.IsNullOrWhiteSpace(incoming.InvoicePrefix))
            {
                prefix = incoming.InvoicePrefix.Trim().ToUpperInvariant();

                if (!PrefixPattern().IsMatch(prefix) || prefix == BillingSettingsMappings.DefaultSeries)
                    return BillingSettingsErrors.PrefixInvalid;
            }

            if (incoming.DefaultBusMonthlyFee is <= 0)
                return BillingSettingsErrors.BusFeeInvalid;

            var config = settings.Branches.FirstOrDefault(b => b.BranchId == incoming.BranchId);
            if (config is null)
            {
                config = new BranchBillingConfig
                {
                    BranchId       = incoming.BranchId,
                    CreatedOn      = DateTimeOffset.UtcNow,
                    CreatedByEmail = model.CreatedByEmail,
                    CreatedByName  = model.CreatedByName,
                    StatusId       = (short)EntityStatusEnum.Active
                };
                settings.Branches.Add(config);
            }

            config.InvoicePrefix        = prefix;
            config.DefaultBusMonthlyFee = incoming.DefaultBusMonthlyFee;
        }

        // Prefixes are unique in the center.
        var prefixes = settings.Branches
            .Where(b => !string.IsNullOrEmpty(b.InvoicePrefix))
            .Select(b => b.InvoicePrefix!.ToUpperInvariant())
            .ToList();

        return prefixes.Count != prefixes.Distinct().Count() ? BillingSettingsErrors.PrefixDuplicate : null;
    }

    private static bool IsCurrency(string? currency)
        => currency is { Length: 3 } && currency.All(char.IsLetter);

    private Result<BillingSettingsDto> Fail(string why, Error error)
    {
        _logger.LogInformation("UpdateBillingSettings: rejected — {Why}", why);
        return Result.Failure<BillingSettingsDto>(error);
    }
}
