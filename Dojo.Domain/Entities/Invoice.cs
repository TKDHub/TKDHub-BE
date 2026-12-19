using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// What a family owes (docs/students-and-billing.md §10). One invoice per family per branch per checkout; Add bus makes
/// a small one of its own. Immutable once issued: only the payment totals and the void fields ever change. Void instead
/// of delete, owner only, and only when nothing is paid.
/// </summary>
/// <remarks>
/// <c>AmountPaid</c>, <c>Balance</c> and <c>PaymentStatus</c> are stored so lists and finance aggregates can filter on
/// them; they always follow from the valid payments, and the lines add up to <c>Total</c>.
/// </remarks>
public sealed class Invoice : AuditableEntity<Guid>, IHasBranch
{
    /// <summary><c>DTA-2026-00042</c>: the branch's prefix (or <c>INV</c>), the year and a gapless sequence.</summary>
    [Searchable] public string Number { get; set; } = string.Empty;
    public string Series { get; set; } = string.Empty;
    public int    Year   { get; set; }
    public int    Seq    { get; set; }

    [Searchable] public Guid BranchId { get; set; }
    [Searchable] public Guid FamilyId { get; set; }

    // ── Bill-to snapshot (at sale time) ──────────────────────────
    public string  BillToFamilyName   { get; set; } = string.Empty;
    public string? BillToGuardianName { get; set; }
    public string? BillToPhone        { get; set; }

    [Searchable] public DateOnly IssueDate { get; set; }
    [Searchable] public DateOnly DueDate   { get; set; }

    public InvoiceKindEnum Kind { get; set; } = InvoiceKindEnum.Checkout;

    // ── Amounts ──────────────────────────────────────────────────
    [Searchable] public decimal Total      { get; set; }
    [Searchable] public decimal AmountPaid { get; set; }
    [Searchable] public decimal Balance    { get; set; }

    [Searchable] public InvoicePaymentStatusEnum PaymentStatus { get; set; } = InvoicePaymentStatusEnum.Unpaid;
    [Searchable] public InvoiceStatusEnum        Status        { get; set; } = InvoiceStatusEnum.Issued;

    // ── Void audit (set only when Status == Void) ────────────────
    public DateTimeOffset? VoidedOn      { get; set; }
    public string?         VoidedByEmail { get; set; }
    public string?         VoidedByName  { get; set; }
    public string?         VoidReason    { get; set; }
    public string?         VoidNote      { get; set; }

    public string? LastReceiptNumber { get; set; }

    public ICollection<InvoiceLine> Lines       { get; set; } = [];
    public ICollection<Payment>     Payments    { get; set; } = [];
    public ICollection<Enrollment>  Enrollments { get; set; } = [];

    /// <summary>Not paid: <c>AmountPaid = 0</c> and <c>Total &gt; 0</c>. Partially paid: in between. Paid: <c>AmountPaid ≥ Total</c> (a zero-total invoice is paid at once).</summary>
    public static InvoicePaymentStatusEnum StatusFor(decimal total, decimal amountPaid)
        => amountPaid >= total ? InvoicePaymentStatusEnum.Paid
         : amountPaid <= 0     ? InvoicePaymentStatusEnum.Unpaid
         :                       InvoicePaymentStatusEnum.PartiallyPaid;

    /// <summary>Applies the new paid amount: balance and payment status follow (never chosen by staff).</summary>
    public void ApplyPaid(decimal amountPaid)
    {
        AmountPaid    = amountPaid;
        Balance       = Math.Max(Total - amountPaid, 0m);
        PaymentStatus = StatusFor(Total, amountPaid);
    }

    /// <summary>Overdue is a badge, not a fourth status: not paid in full and past the due date.</summary>
    public bool IsOverdue(DateOnly today)
        => Status == InvoiceStatusEnum.Issued && Balance > 0 && DueDate < today;
}

/// <summary>One line of an invoice. Discounts are negative, and the lines add up to the invoice total.</summary>
public sealed class InvoiceLine : AuditableEntity<Guid>, IHasBranch
{
    public Guid BranchId  { get; set; }
    public Guid InvoiceId { get; set; }

    public InvoiceLineTypeEnum Type        { get; set; }
    public string              Description { get; set; } = string.Empty;
    public Guid?               StudentId    { get; set; }
    public Guid?               EnrollmentId { get; set; }
    public decimal             Amount      { get; set; }
    public int                 SortOrder   { get; set; }

    public Invoice Invoice { get; set; } = null!;
}
