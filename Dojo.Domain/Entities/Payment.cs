using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// What a family paid (docs/students-and-billing.md §10). Partial payments over time are the installments. Never
/// deleted: a mistake is voided by the owner with a reason, and the invoice owes the amount again.
/// </summary>
public sealed class Payment : AuditableEntity<Guid>, IHasBranch
{
    /// <summary><c>R-DTA-2026-00017</c>: gapless per series per year.</summary>
    [Searchable] public string ReceiptNumber { get; set; } = string.Empty;
    public string Series { get; set; } = string.Empty;
    public int    Year   { get; set; }
    public int    Seq    { get; set; }

    [Searchable] public Guid BranchId  { get; set; }
    [Searchable] public Guid InvoiceId { get; set; }
    [Searchable] public Guid FamilyId  { get; set; }

    /// <summary>More than 0 and at most the invoice's balance.</summary>
    [Searchable] public decimal Amount { get; set; }
    [Searchable] public PaymentMethodEnum Method { get; set; }

    public string? Reference { get; set; }
    public string? Note      { get; set; }

    /// <summary>The day the money was received: at most 30 days back, never before the invoice date. Income counts on this day.</summary>
    [Searchable] public DateOnly PaidOn { get; set; }

    [Searchable] public RecordStatusEnum Status { get; set; } = RecordStatusEnum.Valid;

    // ── Void audit (owner only) ──────────────────────────────────
    public DateTimeOffset? VoidedOn      { get; set; }
    public string?         VoidedByEmail { get; set; }
    public string?         VoidedByName  { get; set; }
    public string?         VoidReason    { get; set; }
    public string?         VoidNote      { get; set; }

    public Invoice Invoice { get; set; } = null!;
}
