using Dojo.Application.Models.Family;

namespace Dojo.Application.Models.Student;

/// <summary>
/// Registers a student (docs/students-and-billing.md §6): one transaction that finds or creates the family, takes the
/// next student number, creates the student and writes the first rank history entry. No plan is chosen here: a
/// subscription is sold at checkout.
/// </summary>
public sealed record RegisterStudentModel
{
    /// <summary>A GUID the app creates once per save. Sending it again creates nothing and returns the first result.</summary>
    public Guid? RequestId { get; init; }

    // ── The family ───────────────────────────────────────────────
    /// <summary>An existing family at this branch (found by phone). Leave empty to create a new one.</summary>
    public Guid? FamilyId { get; init; }

    /// <summary>
    /// A new family's details (name and guardians). Not needed when <see cref="FamilyId"/> is given, or when the student
    /// pays for themselves (<see cref="PaysForSelf"/>).
    /// </summary>
    public FamilyModel? NewFamily { get; init; }

    /// <summary>An adult who pays for themselves gets a family of one, created automatically ("Pays for self").</summary>
    public bool PaysForSelf { get; init; }

    // ── Identity ────────────────────────────────────────────────
    /// <summary>
    /// The whole name in one field. When sent, it is used instead of first and last name: the first word is the
    /// first name and the rest the last name.
    /// </summary>
    public string? FullName { get; init; }

    public string  FirstName   { get; init; } = string.Empty;
    public string  LastName    { get; init; } = string.Empty;
    public string? NameAr      { get; init; }

    /// <summary>Phone and email are for adults. Minors use the guardian's contact.</summary>
    public string? PhoneNumber { get; init; }
    public string? Email       { get; init; }

    // ── Demographics ─────────────────────────────────────────────
    public DateOnly DateOfBirth { get; init; }
    public string   Gender      { get; init; } = string.Empty;

    // ── Taekwondo ────────────────────────────────────────────────
    /// <summary>The rank the student starts with: <c>White</c> … <c>BlackIX</c>. Defaults to White.</summary>
    public string  BeltLevel    { get; init; } = "White";
    public DateOnly? JoinedOn   { get; init; }
    public string? FederationId { get; init; }
    public string? UniformSize  { get; init; }

    // ── Health and safety ────────────────────────────────────────
    public string? MedicalConditions { get; init; }
    public string? Allergies         { get; init; }
    public string? Medications       { get; init; }
    public string? Injuries          { get; init; }
    public string? BloodType         { get; init; }
    public string? EmergencyContact  { get; init; }

    // ── Other ────────────────────────────────────────────────────
    public string? Notes           { get; init; }
    public string? ProfileImageUrl { get; init; }

    // ── Latest weight and height (optional) ─────────────────────
    public decimal? WeightKg { get; init; }
    public decimal? HeightCm { get; init; }

    /// <summary>Today when left out and a weight or height is sent.</summary>
    public DateOnly? MeasuredOn { get; init; }

    // ── Audit (set by controller, not from request body) ─────────
    public string CreatedByEmail { get; set; } = string.Empty;
    public string CreatedByName  { get; set; } = string.Empty;
}

/// <summary>Edits a student's personal, contact, health and taekwondo details (the same form as registration's "student details").</summary>
public sealed record UpdateStudentProfileModel
{
    public Guid? StudentId { get; set; }

    /// <summary>
    /// The whole name in one field. When sent, it is used instead of first and last name: the first word is the
    /// first name and the rest the last name.
    /// </summary>
    public string? FullName { get; init; }

    public string  FirstName   { get; init; } = string.Empty;
    public string  LastName    { get; init; } = string.Empty;
    public string? NameAr      { get; init; }
    public string? PhoneNumber { get; init; }
    public string? Email       { get; init; }

    public DateOnly DateOfBirth { get; init; }
    public string   Gender      { get; init; } = string.Empty;

    public string? FederationId { get; init; }
    public string? UniformSize  { get; init; }

    public string? MedicalConditions { get; init; }
    public string? Allergies         { get; init; }
    public string? Medications       { get; init; }
    public string? Injuries          { get; init; }
    public string? BloodType         { get; init; }
    public string? EmergencyContact  { get; init; }

    public string? Notes { get; init; }

    public string? ModifiedByEmail { get; set; }
    public string? ModifiedByName  { get; set; }
}

/// <summary>Mark as left (Stopped training by default, Moved away, Injury or health, Joined another club, Other).</summary>
public sealed record MarkStudentLeftModel
{
    public Guid?   StudentId { get; set; }
    public string  Reason    { get; init; } = "StoppedTraining";

    /// <summary>The day the student left. Today when left out.</summary>
    public DateOnly? LeftOn { get; init; }

    public string? Note      { get; init; }

    public string? ModifiedByEmail { get; set; }
    public string? ModifiedByName  { get; set; }
}

/// <summary>A rank correction, with a note (for example a student who joins with a belt).</summary>
public sealed record CorrectRankModel
{
    public Guid?   StudentId { get; set; }
    public string  Rank      { get; init; } = string.Empty;
    public string  Note      { get; init; } = string.Empty;

    public string? ModifiedByEmail { get; set; }
    public string? ModifiedByName  { get; set; }
}
