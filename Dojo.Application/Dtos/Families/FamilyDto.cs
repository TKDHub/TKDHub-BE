namespace Dojo.Application.Dtos.Families;

public sealed class FamilyDto
{
    public Guid    Id         { get; init; }
    public Guid    TenantId   { get; init; }
    public Guid    BranchId   { get; init; }
    public string  Name       { get; init; } = string.Empty;
    public string? Address    { get; init; }
    public string? Notes      { get; init; }
    public bool    SelfPaying { get; init; }

    /// <summary>The primary guardian's phone: what staff search by.</summary>
    public string? PrimaryPhone { get; init; }

    public List<GuardianDto>       Guardians { get; init; } = [];

    /// <summary>The family's students (populated on GetById and find-by-phone).</summary>
    public List<FamilyStudentDto>? Students  { get; init; }

    public DateTimeOffset  CreatedOn  { get; init; }
    public DateTimeOffset? ModifiedOn { get; init; }
}

public sealed class GuardianDto
{
    public string  Name      { get; init; } = string.Empty;
    public string  Relation  { get; init; } = string.Empty;
    public string  Phone     { get; init; } = string.Empty;
    public string? Email     { get; init; }
    public bool    IsPrimary { get; init; }
}

/// <summary>A student as the family screen lists them: no amounts, just the badge and the Balance due hint.</summary>
public sealed class FamilyStudentDto
{
    public Guid     Id                 { get; init; }
    public string   FullName           { get; init; } = string.Empty;
    public string?  NameAr             { get; init; }
    public string?  StudentNumberLabel { get; init; }
    public string   BeltLevel          { get; init; } = string.Empty;
    public string   SubscriptionStatus { get; init; } = string.Empty;
    public DateOnly? MembershipEndDate { get; init; }
    public bool     HasBalanceDue      { get; init; }
}
