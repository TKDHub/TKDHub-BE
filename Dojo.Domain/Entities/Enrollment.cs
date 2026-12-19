using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// What a student bought, for which dates (docs/students-and-billing.md §7). The app says "Subscription"; code and data
/// say Enrollment so it is never confused with the center's own platform subscription.
/// </summary>
/// <remarks>
/// The terms are copied at sale time: editing or archiving the plan later changes nothing already sold. Never edited
/// after the fact: an invoice void cancels it, an unfreeze moves its dates, nothing else changes it.
/// </remarks>
public sealed class Enrollment : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid BranchId  { get; set; }
    [Searchable] public Guid StudentId { get; set; }
    [Searchable] public Guid FamilyId  { get; set; }
    [Searchable] public Guid InvoiceId { get; set; }

    // ── Plan snapshot ────────────────────────────────────────────
    public Guid    PlanId              { get; set; }
    public string  PlanName            { get; set; } = string.Empty;
    public int     PlanDurationMonths  { get; set; }
    public int?    PlanSessionsPerWeek { get; set; }

    // ── Dates (YYYY-MM-DD, both days included) ───────────────────
    [Searchable] public DateOnly StartDate { get; set; }
    [Searchable] public DateOnly EndDate   { get; set; }
    public EnrollmentKindEnum    Kind      { get; set; }
    public Guid?                 PreviousEnrollmentId { get; set; }

    // ── Price ────────────────────────────────────────────────────
    public decimal PlanPrice { get; set; }

    public Guid?             DiscountReasonId   { get; set; }
    public string?           DiscountReasonName { get; set; }
    public DiscountTypeEnum? DiscountType       { get; set; }
    public decimal           DiscountValue      { get; set; }
    public decimal           DiscountAmount     { get; set; }
    public string?           DiscountNote       { get; set; }
    public string?           DiscountByEmail    { get; set; }

    /// <summary>The plan price after the discount.</summary>
    public decimal PlanFee { get; set; }

    // ── Bus (per month × the plan's months) ──────────────────────
    public decimal? BusMonthlyAmount { get; set; }
    public int      BusMonths        { get; set; }
    public decimal  BusAmount        { get; set; }
    public string?  BusPickupArea    { get; set; }

    public decimal RegistrationFee { get; set; }

    /// <summary><c>PlanFee + BusAmount + RegistrationFee</c>.</summary>
    public decimal Total { get; set; }

    // ── Cancelled when its invoice is voided (owner only) ────────
    [Searchable] public bool IsCancelled { get; set; }
    public DateTimeOffset?   CancelledOn      { get; set; }
    public string?           CancelledByEmail { get; set; }
    public string?           CancelledByName  { get; set; }

    /// <summary>The days unfreezes moved its dates by (docs §7, Freeze).</summary>
    public int FreezeDays { get; set; }

    public Student Student { get; set; } = null!;
    public Invoice Invoice { get; set; } = null!;
}
