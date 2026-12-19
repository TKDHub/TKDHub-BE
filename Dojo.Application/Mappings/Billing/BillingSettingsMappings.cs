using Dojo.Application.Dtos.Billing;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Services.Checkout;
using Shared.Domain.Enums;

namespace Dojo.Application.Mappings.Billing;

public static class BillingSettingsMappings
{
    /// <summary>The series a branch without a prefix uses (<c>INV-2026-00042</c>). It is reserved: no branch can have it as a prefix.</summary>
    public const string DefaultSeries = "INV";

    /// <summary>
    /// The documented defaults (docs §11): JOD, no registration fee, 7 days reminder and grace, manager cap 10%,
    /// and the reasons Family discount 5% (the family one, locked at 5%), Promotion and Other (note required).
    /// </summary>
    public static BillingSettings CreateDefaults(string actorEmail, string actorName)
    {
        var now = DateTimeOffset.UtcNow;

        BillingSettings settings = new()
        {
            CreatedOn      = now,
            CreatedByEmail = actorEmail,
            CreatedByName  = actorName,
            StatusId       = (short)EntityStatusEnum.Active
        };

        settings.DiscountReasons.Add(new DiscountReason
        {
            Name = "Family discount", DefaultType = DiscountTypeEnum.Percentage, DefaultValue = 5,
            StaffCanChangeValue = false, NoteRequired = false, IsFamily = true, SortOrder = 0,
            CreatedOn = now, CreatedByEmail = actorEmail, CreatedByName = actorName, StatusId = (short)EntityStatusEnum.Active
        });
        settings.DiscountReasons.Add(new DiscountReason
        {
            Name = "Promotion", StaffCanChangeValue = true, SortOrder = 1,
            CreatedOn = now, CreatedByEmail = actorEmail, CreatedByName = actorName, StatusId = (short)EntityStatusEnum.Active
        });
        settings.DiscountReasons.Add(new DiscountReason
        {
            Name = "Other", StaffCanChangeValue = true, NoteRequired = true, SortOrder = 2,
            CreatedOn = now, CreatedByEmail = actorEmail, CreatedByName = actorName, StatusId = (short)EntityStatusEnum.Active
        });

        return settings;
    }

    public static BillingSettingsDto ToDto(this BillingSettings settings)
        => new()
        {
            Currency                      = settings.Currency,
            RegistrationFee               = settings.RegistrationFee,
            ChargeRegistrationFeeOnRejoin = settings.ChargeRegistrationFeeOnRejoin,
            RenewalReminderDays           = settings.RenewalReminderDays,
            GraceDays                     = settings.GraceDays,
            InvoiceDueDays                = settings.InvoiceDueDays,
            ManagerDiscountCapPercent     = settings.ManagerDiscountCapPercent,
            FrontDeskDiscountCapPercent   = settings.FrontDeskDiscountCapPercent,
            DiscountReasons = settings.DiscountReasons
                .OrderBy(r => r.SortOrder).ThenBy(r => r.Name)
                .Select(r => new DiscountReasonDto
                {
                    // Defaults that were never stored have no id yet.
                    Id                  = r.Id == Guid.Empty ? null : r.Id,
                    Name                = r.Name,
                    DefaultType         = r.DefaultType?.ToString(),
                    DefaultValue        = r.DefaultValue,
                    StaffCanChangeValue = r.StaffCanChangeValue,
                    NoteRequired        = r.NoteRequired,
                    IsFamily            = r.IsFamily,
                    Archived            = r.StatusId != (short)EntityStatusEnum.Active,
                    Order               = r.SortOrder
                }).ToList(),
            Branches = settings.Branches
                .OrderBy(b => b.BranchId)
                .Select(b => new BranchBillingDto
                {
                    BranchId             = b.BranchId,
                    InvoicePrefix        = b.InvoicePrefix,
                    DefaultBusMonthlyFee = b.DefaultBusMonthlyFee
                }).ToList()
        };

    /// <summary>What the calculator needs from the settings.</summary>
    public static BillingRules ToRules(this BillingSettings settings)
    {
        var family = settings.DiscountReasons
            .Where(r => r.IsFamily && r.StatusId == (short)EntityStatusEnum.Active && r.DefaultValue is not null)
            .Select(r => new DiscountInput(
                r.Id, r.Name, r.DefaultType ?? DiscountTypeEnum.Percentage, r.DefaultValue!.Value,
                IsFamily: true, NoteRequired: r.NoteRequired))
            .FirstOrDefault();

        return new BillingRules
        {
            GraceDays                     = settings.GraceDays,
            RegistrationFee               = settings.RegistrationFee,
            ChargeRegistrationFeeOnRejoin = settings.ChargeRegistrationFeeOnRejoin,
            InvoiceDueDays                = settings.InvoiceDueDays,
            ManagerDiscountCapPercent     = settings.ManagerDiscountCapPercent,
            FrontDeskDiscountCapPercent   = settings.FrontDeskDiscountCapPercent,
            FamilyDiscount                = family
        };
    }

    /// <summary>The invoice series of a branch: its prefix, or <c>INV</c>.</summary>
    public static string SeriesFor(this BillingSettings settings, Guid branchId)
        => settings.Branches.FirstOrDefault(b => b.BranchId == branchId)?.InvoicePrefix is { Length: > 0 } prefix
            ? prefix
            : DefaultSeries;

    public static decimal? DefaultBusFeeFor(this BillingSettings settings, Guid branchId)
        => settings.Branches.FirstOrDefault(b => b.BranchId == branchId)?.DefaultBusMonthlyFee;
}
