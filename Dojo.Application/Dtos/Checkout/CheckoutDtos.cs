using Dojo.Application.Dtos.Invoices;

namespace Dojo.Application.Dtos.Checkout;

/// <summary>A checkout priced live: nothing is saved.</summary>
public sealed class CheckoutQuoteDto
{
    public string Currency { get; init; } = "JOD";

    public List<CheckoutLineQuoteDto> Lines { get; init; } = [];

    public decimal Total { get; init; }

    /// <summary>True when every line is valid and Confirm can go ahead.</summary>
    public bool IsValid { get; init; }
}

public sealed class CheckoutLineQuoteDto
{
    public Guid    StudentId   { get; init; }
    public string  StudentName { get; init; } = string.Empty;

    public Guid    PlanId         { get; init; }
    public string  PlanName       { get; init; } = string.Empty;
    public int     DurationMonths { get; init; }
    public int?    SessionsPerWeek { get; init; }
    public decimal PlanPrice      { get; init; }

    // ── Dates ────────────────────────────────────────────────────
    public DateOnly  StartDate  { get; init; }
    public DateOnly  EndDate    { get; init; }
    public DateOnly? PreviousEndDate { get; init; }

    /// <summary>New, Renewal or Rejoin, worked out from the dates.</summary>
    public string Kind { get; init; } = string.Empty;

    /// <summary>The start staff would be offered, and the range they may pick from.</summary>
    public DateOnly SuggestedStartDate { get; init; }
    public DateOnly StartDateFirst     { get; init; }
    public DateOnly StartDateLast      { get; init; }

    // ── Discount ─────────────────────────────────────────────────
    public bool FamilyEligible { get; init; }
    public CheckoutDiscountDto? Discount { get; init; }

    /// <summary>The most this seller may take off the plan ("Up to 10% (4.500 JOD)"), or null for no limit (owners).</summary>
    public decimal? DiscountLimit { get; init; }

    // ── Bus and fees ─────────────────────────────────────────────
    public decimal? BusMonthlyFee { get; init; }
    public int      BusMonths     { get; init; }
    public decimal  BusAmount     { get; init; }
    public decimal  RegistrationFee { get; init; }

    /// <summary>The plan price after the discount.</summary>
    public decimal PlanFee { get; init; }
    public decimal Total   { get; init; }

    /// <summary>What is wrong with the line (empty when it is valid): DiscountInvalid, DiscountOverLimit, …</summary>
    public List<string> Issues { get; init; } = [];
}

public sealed class CheckoutDiscountDto
{
    public Guid?   ReasonId   { get; init; }
    public string  ReasonName { get; init; } = string.Empty;
    public string  Type       { get; init; } = string.Empty;
    public decimal Value      { get; init; }
    public decimal Amount     { get; init; }
    public string? Note       { get; init; }
}

/// <summary>The "Saved" screen: the numbered invoice, and the receipt when something was paid.</summary>
public sealed class CheckoutResultDto
{
    public InvoiceDto Invoice { get; init; } = null!;

    /// <summary>The receipt of the payment made now, when there was one.</summary>
    public string? ReceiptNumber { get; init; }

    /// <summary>True when a Confirm pressed again found the checkout already saved and returned it.</summary>
    public bool AlreadySaved { get; init; }
}
