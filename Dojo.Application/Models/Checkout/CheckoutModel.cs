using Dojo.Domain.Enums;

namespace Dojo.Application.Models.Checkout;

/// <summary>
/// A checkout (docs/students-and-billing.md §10): one card per child, then the payment. Used both to price it live
/// (<c>quote</c>, saves nothing) and to confirm it (one transaction). Leaving checkout saves nothing and uses no number.
/// </summary>
public sealed record CheckoutModel
{
    /// <summary>The family that pays. Every child must belong to it, at the branch of the request.</summary>
    public Guid FamilyId { get; init; }

    /// <summary>
    /// A client-made id for this checkout, which becomes the invoice's id. If the connection drops after Confirm and
    /// staff press it again, the invoice already exists and is returned instead of being saved twice.
    /// </summary>
    public Guid? CheckoutId { get; init; }

    /// <summary>One line per child, at most 6.</summary>
    public List<CheckoutLineModel> Lines { get; init; } = [];

    /// <summary>What is paid now. Leave empty (or amount 0) for "Nothing now".</summary>
    public CheckoutPaymentModel? Payment { get; init; }

    /// <summary>
    /// The total the screen showed. When given and different from the server's price, Confirm saves nothing and
    /// says the price changed meanwhile.
    /// </summary>
    public decimal? ExpectedTotal { get; init; }

    // ── Audit (set by controller, not from request body) ─────────
    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}

public sealed record CheckoutLineModel
{
    public Guid StudentId { get; init; }
    public Guid PlanId    { get; init; }

    /// <summary>Optional. Defaults to the suggested start (the day after the last end, within the grace period, or today). 30 days back to 60 ahead.</summary>
    public DateOnly? StartDate { get; init; }

    // ── Discount: pick the reason first, then the value (at most one per plan line) ─────────────
    public Guid?             DiscountReasonId { get; init; }
    public DiscountTypeEnum? DiscountType     { get; init; }
    public decimal?          DiscountValue    { get; init; }
    public string?           DiscountNote     { get; init; }

    // ── Bus: always per month; the total is worked out ───────────────────────────────────────────
    public decimal? BusMonthlyFee { get; init; }
    public string?  BusPickupArea { get; init; }
}

public sealed record CheckoutPaymentModel
{
    /// <summary>Paid now: more than 0 and at most the total. The status (paid, partly paid, not paid) is worked out.</summary>
    public decimal Amount { get; init; }

    public PaymentMethodEnum? Method { get; init; }
    public string?            Reference { get; init; }
    public string?            Note      { get; init; }

    /// <summary>"Balance due by", when not paid in full: today + the invoice due days. Staff can change it.</summary>
    public DateOnly? DueDate { get; init; }
}
