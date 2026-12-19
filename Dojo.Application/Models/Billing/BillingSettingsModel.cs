using Dojo.Domain.Enums;

namespace Dojo.Application.Models.Billing;

/// <summary>
/// The owner's billing settings (docs/students-and-billing.md §11). Saved as one document: the center-wide fields, the
/// discount reasons (matched by <c>Id</c>; a reason that is not listed is left as it was) and the per-branch options.
/// </summary>
public sealed record BillingSettingsModel
{
    public string  Currency                      { get; init; } = "JOD";
    public decimal RegistrationFee               { get; init; }
    public bool    ChargeRegistrationFeeOnRejoin { get; init; }
    public int     RenewalReminderDays           { get; init; } = 7;
    public int     GraceDays                     { get; init; } = 7;
    public int     InvoiceDueDays                { get; init; }
    public int     ManagerDiscountCapPercent     { get; init; } = 10;
    public int     FrontDeskDiscountCapPercent   { get; init; } = 5;

    public List<DiscountReasonModel> DiscountReasons { get; init; } = [];
    public List<BranchBillingModel>  Branches        { get; init; } = [];

    // ── Audit (set by controller, not from request body) ─────────
    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}

public sealed record DiscountReasonModel
{
    /// <summary>Null for a new reason.</summary>
    public Guid?   Id           { get; init; }
    public string  Name         { get; init; } = string.Empty;

    /// <summary>Picking the reason fills these in (optional): a percent 1-100, or a fixed amount more than 0.</summary>
    public DiscountTypeEnum? DefaultType  { get; init; }
    public decimal?          DefaultValue { get; init; }

    public bool StaffCanChangeValue { get; init; } = true;
    public bool NoteRequired        { get; init; }

    /// <summary>Exactly one reason is the family discount, and it cannot be archived.</summary>
    public bool IsFamily { get; init; }

    /// <summary>Archive instead of delete.</summary>
    public bool Archived { get; init; }
    public int  Order    { get; init; }
}

public sealed record BranchBillingModel
{
    public Guid     BranchId             { get; init; }

    /// <summary>Optional, 2-6 letters or digits, starting with a letter, unique in the center, not <c>INV</c>.</summary>
    public string?  InvoicePrefix        { get; init; }
    public decimal? DefaultBusMonthlyFee { get; init; }
}
