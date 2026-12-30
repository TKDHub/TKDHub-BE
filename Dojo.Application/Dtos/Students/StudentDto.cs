namespace Dojo.Application.Dtos.Students;

public sealed class StudentDto
{
    public Guid    Id       { get; init; }
    public Guid    TenantId { get; init; }
    public Guid    BranchId { get; init; }

    // ── Family and number ────────────────────────────────────────
    public Guid?   FamilyId           { get; init; }
    public int?    StudentNumber      { get; init; }
    /// <summary>The number as shown under the name: <c>S-00124</c>.</summary>
    public string? StudentNumberLabel { get; init; }

    // ── Identity ────────────────────────────────────────────────
    public string  FirstName   { get; init; } = string.Empty;
    public string  LastName    { get; init; } = string.Empty;
    public string  FullName    { get; init; } = string.Empty;
    public string? NameAr      { get; init; }
    public string? Email       { get; init; }
    public string  PhoneNumber { get; init; } = string.Empty;

    // ── Demographics ─────────────────────────────────────────────
    public DateOnly DateOfBirth { get; init; }
    public string   Gender      { get; init; } = string.Empty;

    // ── Membership ───────────────────────────────────────────────
    public DateOnly? JoinedOn { get; init; }
    public DateOnly StartDate { get; init; }
    /// <summary>The end of the latest subscription (the membership end date); null until the first subscription is sold.</summary>
    public DateOnly? EndDate  { get; init; }
    public string   BeltLevel { get; init; } = string.Empty;
    public Guid?    SubscriptionPlanId   { get; init; }
    public string   SubscriptionPlanName { get; init; } = string.Empty;

    // ── Summary of the latest subscription (no amounts) ──────────
    public Guid?   CurrentEnrollmentId { get; init; }
    public string? CurrentPlanName     { get; init; }
    /// <summary>A yes/no hint: the family owes money. Never the amount.</summary>
    public bool    HasBalanceDue       { get; init; }

    // ── Snapshot (frozen at registration) ────────────────────────
    public decimal  Price          { get; init; }
    public string   Currency       { get; init; } = string.Empty;
    public int      DurationMonths { get; init; }

    // ── Optional ─────────────────────────────────────────────────
    public string? ProfileImageUrl { get; init; }
    public string? EmergencyContact { get; init; }

    // ── Health and safety ────────────────────────────────────────
    public string? MedicalConditions { get; init; }
    public string? Allergies         { get; init; }
    public string? Medications       { get; init; }
    public string? Injuries          { get; init; }
    public string? BloodType         { get; init; }
    /// <summary>True when anything health-related is filled in: shows the red Medical alert chip.</summary>
    public bool    MedicalAlert      { get; init; }

    // ── Taekwondo ────────────────────────────────────────────────
    public string? FederationId { get; init; }
    public string? UniformSize  { get; init; }
    public string? Notes        { get; init; }

    // ── Left the center ──────────────────────────────────────────
    public DateOnly? LeftOn     { get; init; }
    public string?   LeftReason { get; init; }
    public string?   LeftNote   { get; init; }

    // ── Status ───────────────────────────────────────────────────
    /// <summary>The stored lifecycle state (Active / Inactive / Frozen).</summary>
    public string Status { get; init; } = string.Empty;

    /// <summary>
    /// The calculated badge: Active, EndsSoon, Expired, Frozen, NoSubscription or Left (docs §6). Worked out on the
    /// day of the request with the default reminder window; never stored.
    /// </summary>
    public string SubscriptionStatus { get; init; } = string.Empty;

    // ── Freeze audit (populated only when Status == Frozen) ──────
    public DateOnly? FrozenOn              { get; init; }
    public string?   FrozenByEmail         { get; init; }
    public string?   FrozenByName          { get; init; }
    public int?      RemainingDurationDays { get; init; }

    /// <summary>The day the running freeze started. Same value as <see cref="FrozenOn"/>.</summary>
    public DateOnly? FrozenSince  { get; init; }
    public string?   FreezeReason { get; init; }
    public string?   FreezeNote   { get; init; }

    public decimal?  WeightKg   { get; init; }
    public decimal?  HeightCm   { get; init; }
    public DateOnly? MeasuredOn { get; init; }
}
