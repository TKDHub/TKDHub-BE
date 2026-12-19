using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// The center's billing settings (docs/students-and-billing.md §11): one row per tenant. The owner writes it;
/// owners and managers read it. Currency is center-wide, never per branch.
/// </summary>
public sealed class BillingSettings : AuditableEntity<Guid>
{
    public string  Currency                      { get; set; } = "JOD";
    public decimal RegistrationFee               { get; set; }
    public bool    ChargeRegistrationFeeOnRejoin { get; set; }
    public int     RenewalReminderDays           { get; set; } = 7;
    public int     GraceDays                     { get; set; } = 7;
    public int     InvoiceDueDays                { get; set; }
    public int     ManagerDiscountCapPercent     { get; set; } = 10;
    public int     FrontDeskDiscountCapPercent   { get; set; } = 5;

    public ICollection<DiscountReason>      DiscountReasons { get; set; } = [];
    public ICollection<BranchBillingConfig> Branches        { get; set; } = [];
}

/// <summary>
/// An owner-defined, center-wide reason for a discount. Exactly one reason has <see cref="IsFamily"/>; it cannot be
/// archived. Archived reasons keep their name (names stay unique, archived ones too).
/// </summary>
public sealed class DiscountReason : AuditableEntity<Guid>
{
    public Guid   BillingSettingsId { get; set; }
    public string Name              { get; set; } = string.Empty;

    /// <summary>Picking the reason fills these in (optional).</summary>
    public DiscountTypeEnum? DefaultType  { get; set; }
    public decimal?          DefaultValue { get; set; }

    public bool StaffCanChangeValue { get; set; } = true;
    public bool NoteRequired        { get; set; }
    public bool IsFamily            { get; set; }
    public int  SortOrder           { get; set; }

    public BillingSettings BillingSettings { get; set; } = null!;
}

/// <summary>Per-branch billing options: an optional invoice prefix (e.g. DTA) and an optional default bus fee.</summary>
public sealed class BranchBillingConfig : AuditableEntity<Guid>
{
    public Guid     BillingSettingsId     { get; set; }
    public Guid     BranchId              { get; set; }
    public string?  InvoicePrefix         { get; set; }
    public decimal? DefaultBusMonthlyFee  { get; set; }

    public BillingSettings BillingSettings { get; set; } = null!;
}
