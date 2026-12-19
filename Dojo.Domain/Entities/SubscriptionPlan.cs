using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

public sealed class SubscriptionPlan : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid    BranchId       { get; set; }
    [Searchable] public string  Name           { get; set; } = string.Empty;
    [Searchable] public string? Description    { get; set; }
    [Searchable] public int     DurationMonths { get; set; }
    [Searchable] public decimal Price          { get; set; }

    /// <summary>Optional; empty means unlimited. Attendance uses it to warn about extra sessions.</summary>
    [Searchable] public int?    SessionsPerWeek { get; set; }

    /// <summary>
    /// The first plan of its line, shared by every copy made into other branches. Copies are independent; the link only
    /// lets a later version offer "update the same plan in other branches too".
    /// </summary>
    public Guid? CopiedFromPlanId { get; set; }

    /// <summary>Set by checkout on the plan's first sale. From then on the duration is locked.</summary>
    public DateTimeOffset? FirstSoldAt { get; set; }

    // ── Relations ─────────────────────────────────────────────────
    public ICollection<Student> Students { get; set; } = [];
}
