using Dojo.Domain.Enums;

namespace Dojo.Domain.Services.Checkout;

/// <summary>The billing settings the calculator needs (center-wide).</summary>
public sealed record BillingRules
{
    public int     GraceDays                     { get; init; } = 7;
    public decimal RegistrationFee               { get; init; }
    public bool    ChargeRegistrationFeeOnRejoin { get; init; }
    public int     InvoiceDueDays                { get; init; }
    public int     ManagerDiscountCapPercent     { get; init; } = 10;
    public int     FrontDeskDiscountCapPercent   { get; init; } = 5;

    /// <summary>The family discount reason at its default value, or null when there is none.</summary>
    public DiscountInput? FamilyDiscount { get; init; }
}

/// <summary>A plan as it is sold: the terms copied at sale time.</summary>
public sealed record PlanTerms(
    Guid    Id,
    string  Name,
    int     DurationMonths,
    int?    SessionsPerWeek,
    decimal Price,
    bool    IsActive);

/// <summary>A discount chosen at checkout: the reason, then the value, then a note when the reason asks for one.</summary>
public sealed record DiscountInput(
    Guid             ReasonId,
    string           ReasonName,
    DiscountTypeEnum Type,
    decimal          Value,
    bool             IsFamily     = false,
    bool             NoteRequired = false,
    string?          Note         = null)
{
    public bool HasNote => !string.IsNullOrWhiteSpace(Note);
}

/// <summary>One child's line in a checkout.</summary>
public sealed record CheckoutLineInput(
    Guid           StudentId,
    PlanTerms      Plan,
    DateOnly       StartDate,
    DateOnly?      PreviousEndDate,
    DiscountInput? Discount        = null,
    decimal?       BusMonthlyFee   = null,
    string?        BusPickupArea   = null);

/// <summary>Just what the family discount rule needs to know about a sibling.</summary>
public sealed record SiblingSnapshot(
    Guid      Id,
    Guid      BranchId,
    DateOnly? LeftOn,
    bool      IsFrozen,
    DateOnly? MembershipEndDate);

public enum LineIssue
{
    DiscountInvalid,
    DiscountOverLimit,
    DiscountNoteMissing,
    FamilyDiscountNotEligible,
    BusFeeMissing,
    PlanArchived,
    OverlapsPrevious
}

/// <summary>A line priced.</summary>
public sealed record LineQuote
{
    public required CheckoutLineInput   Line            { get; init; }
    public required EnrollmentKindEnum  Kind            { get; init; }
    public required DateOnly            EndDate         { get; init; }
    public required bool                FamilyEligible  { get; init; }
    public required decimal             DiscountAmount  { get; init; }
    public required decimal             BusAmount       { get; init; }
    public required decimal             RegistrationFee { get; init; }
    public decimal?                     DiscountLimit   { get; init; }
    public IReadOnlySet<LineIssue>      Issues          { get; init; } = new HashSet<LineIssue>();

    public decimal PlanPrice => Line.Plan.Price;
    public decimal PlanFee   => Line.Plan.Price - DiscountAmount;
    public decimal Total     => PlanFee + BusAmount + RegistrationFee;
    public int     BusMonths => BusAmount > 0 ? Line.Plan.DurationMonths : 0;
    public bool    IsValid   => Issues.Count == 0;
}

/// <summary>Every line priced, and the invoice totals.</summary>
public sealed record CheckoutQuote(IReadOnlyList<LineQuote> Lines)
{
    public decimal Total   => Lines.Sum(l => l.Total);
    public bool    IsValid => Lines.Count > 0 && Lines.All(l => l.IsValid);
}
