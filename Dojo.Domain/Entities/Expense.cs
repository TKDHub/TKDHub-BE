using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// Money the center pays out, entered by hand (docs/students-and-billing.md §10, Expenses). Counted on the day it was
/// paid, like income counts on the day it was received. Never edited or deleted: only its void fields and its photo.
/// </summary>
public sealed class Expense : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid BranchId { get; set; }

    /// <summary>The day it was paid: today or up to 90 days back.</summary>
    [Searchable] public DateOnly Date { get; set; }

    [Searchable] public ExpenseCategoryEnum Category { get; set; }

    /// <summary>True for salaries: a manager's lists ask for <c>false</c>, so only the owner ever sees them.</summary>
    [Searchable] public bool OwnerOnly { get; set; }

    [Searchable] public decimal Amount { get; set; }
    [Searchable] public PaymentMethodEnum Method { get; set; }

    public string? PaidTo   { get; set; }
    public string? Note     { get; set; }
    public string? PhotoUrl { get; set; }

    [Searchable] public RecordStatusEnum Status { get; set; } = RecordStatusEnum.Valid;

    public DateTimeOffset? VoidedOn      { get; set; }
    public string?         VoidedByEmail { get; set; }
    public string?         VoidedByName  { get; set; }
    public string?         VoidReason    { get; set; }
    public string?         VoidNote      { get; set; }
}
