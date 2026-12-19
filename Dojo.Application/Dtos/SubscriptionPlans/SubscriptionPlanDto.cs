using Dojo.Application.Dtos.Students;

namespace Dojo.Application.Dtos.SubscriptionPlans;

public sealed class SubscriptionPlanDto
{
    public Guid     Id             { get; init; }
    public Guid     TenantId       { get; init; }
    public Guid     BranchId       { get; init; }
    public string   Name           { get; init; } = string.Empty;
    public string?  Description    { get; init; }
    public int      DurationMonths { get; init; }
    public decimal  Price          { get; init; }
    public int?     SessionsPerWeek { get; init; }
    public string   Currency       { get; init; } = string.Empty;
    public string   Status         { get; init; } = string.Empty;

    /// <summary>The first plan of its line, shared by every copy made into other branches.</summary>
    public Guid?    CopiedFromPlanId { get; init; }

    /// <summary>Set by checkout on the first sale. From then on <see cref="DurationMonths"/> cannot change.</summary>
    public DateTimeOffset? FirstSoldAt { get; init; }
    public bool     DurationLocked => FirstSoldAt is not null;

    public DateTimeOffset  CreatedOn  { get; init; }
    public DateTimeOffset? ModifiedOn { get; init; }

    /// <summary>Populated only on GetById — students currently enrolled in this plan.</summary>
    public List<StudentDto>? Students { get; init; }
}
