namespace Dojo.Application.Models.SubscriptionPlan;

public sealed record SubscriptionPlanModel
{
    public Guid?   PlanId         { get; set; }
    public string  Name           { get; init; } = string.Empty;
    public string? Description    { get; init; }

    /// <summary>1-24 months. Locked once the plan has been sold.</summary>
    public int     DurationMonths { get; init; }
    public decimal Price          { get; init; }

    /// <summary>Optional, 1-14; empty means unlimited. Attendance uses it to warn about extra sessions.</summary>
    public int?    SessionsPerWeek { get; init; }

    /// <summary>
    /// Create only ("Also add to: ☐ Zarqa ☐ Irbid", owners with 2+ branches): an independent copy is made in each of
    /// these branches, in the same save.
    /// </summary>
    public List<Guid> AlsoAddToBranchIds { get; init; } = [];

    public string  CreatedByEmail  { get; set; } = string.Empty;
    public string  CreatedByName   { get; set; } = string.Empty;
    public string? ModifiedByEmail { get; set; }
    public string? ModifiedByName  { get; set; }
}

/// <summary>Copy plans from one branch into others ("Copy plans from another branch"). Copies are independent.</summary>
public sealed record CopyPlansModel
{
    public List<Guid> PlanIds         { get; init; } = [];
    public List<Guid> TargetBranchIds { get; init; } = [];

    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}
