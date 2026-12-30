using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

public sealed class Student : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid BranchId { get; set; }

    // ── Family and number ────────────────────────────────────────
    /// <summary>Every student belongs to exactly one family (null only for students created before families existed).</summary>
    [Searchable] public Guid? FamilyId { get; set; }

    /// <summary>Per center, from the <c>students</c> counter. Shown as <c>S-00124</c>.</summary>
    [Searchable] public int?  StudentNumber { get; set; }

    // ── Identity ────────────────────────────────────────────────
    [Searchable] public string  FirstName    { get; set; } = string.Empty;
    [Searchable] public string  LastName     { get; set; } = string.Empty;
    /// <summary>The name in Arabic (optional).</summary>
    [Searchable] public string? NameAr       { get; set; }
    [Searchable] public string? Email        { get; set; }
    [Searchable] public string  PhoneNumber  { get; set; } = string.Empty;

    // ── Demographics ─────────────────────────────────────────────
    [Searchable] public DateOnly    DateOfBirth { get; set; }
    [Searchable] public GenderEnum  Gender      { get; set; }

    // ── Membership ───────────────────────────────────────────────
    /// <summary>The day the student registered. The current subscription's dates are on the enrollment.</summary>
    [Searchable] public DateOnly?         JoinedOn           { get; set; }

    /// <summary>The start of the latest subscription sold (or the registration day while there is none).</summary>
    [Searchable] public DateOnly          StartDate          { get; set; }

    /// <summary>The end of the latest subscription (<c>membershipEndDate</c>); null while the student has no subscription.</summary>
    [Searchable] public DateOnly?         EndDate            { get; set; }
    [Searchable] public BeltLevelEnum     BeltLevel          { get; set; }
    [Searchable] public Guid?             SubscriptionPlanId { get; set; }

    // ── Summary of the latest subscription (kept in sync by checkout, voids and unfreezes). No amounts. ─────────
    public Guid?   CurrentEnrollmentId { get; set; }
    public string? CurrentPlanName     { get; set; }

    /// <summary>A yes/no hint for lists: the student's family owes money. Never the amount: the invoices stay the truth.</summary>
    [Searchable] public bool HasBalanceDue { get; set; }

    // ── Class enrollment ────────────────────────────────────────────
    // A student belongs to at most one class at a time.
    [Searchable] public Guid? ClassId { get; set; }

    // ── Freeze audit (set only while Status == Frozen) ────────────
    // RemainingDurationDays snapshots how many days were left until EndDate at the moment of
    // freezing — the clock is paused there, ready to resume from wherever the student left off.
    public DateOnly? FrozenOn              { get; set; }
    public string?   FrozenByEmail         { get; set; }
    public string?   FrozenByName          { get; set; }
    public int?      RemainingDurationDays { get; set; }

    public FreezeReasonEnum? FreezeReason { get; set; }
    public string?           FreezeNote   { get; set; }

    // ── Latest weight and height ─────────────────────────────────
    public decimal?  WeightKg   { get; set; }
    public decimal?  HeightCm   { get; set; }
    public DateOnly? MeasuredOn { get; set; }

    // ── Health and safety (anything filled in shows a Medical alert) ─────────────
    public string? MedicalConditions { get; set; }
    public string? Allergies         { get; set; }
    public string? Medications       { get; set; }
    public string? Injuries          { get; set; }
    public string? BloodType         { get; set; }

    // ── Taekwondo ────────────────────────────────────────────────
    public string? FederationId { get; set; }
    public string? UniformSize  { get; set; }
    public string? Notes        { get; set; }

    // ── Left the center (set by "Mark as left"; cleared by "Back to the center") ─────────────
    [Searchable] public DateOnly?        LeftOn     { get; set; }
    public LeaveReasonEnum?              LeftReason { get; set; }
    public string?                       LeftNote   { get; set; }

    // ── Snapshot (frozen at registration) ────────────────────────
    [Searchable] public decimal Price          { get; set; }
    [Searchable] public string  Currency       { get; set; } = string.Empty;
    [Searchable] public int     DurationMonths { get; set; }

    // ── Optional ─────────────────────────────────────────────────
    // NOT [Searchable]: ProfileImageUrl (no use case) and EmergencyContact (third-party PII).
    public string? ProfileImageUrl { get; set; }
    public string? EmergencyContact { get; set; }

    // ── Computed ─────────────────────────────────────────────────
    public string FullName => $"{FirstName} {LastName}".Trim();

    // ── Relations ─────────────────────────────────────────────────
    public SubscriptionPlan?  SubscriptionPlan   { get; set; }
    public Family?            Family             { get; set; }
    public Class?             Class              { get; set; }
}
