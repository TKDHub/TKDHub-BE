using Dojo.Domain.Enums;

namespace Dojo.Application.Models.Family;

/// <summary>
/// Who pays (docs/students-and-billing.md §4): a name and one to four guardians. The primary guardian's phone is
/// required and is what staff search by.
/// </summary>
public sealed record FamilyModel
{
    public Guid?   FamilyId   { get; set; }

    /// <summary>"Hammad family": made from the first child's surname.</summary>
    public string  Name       { get; init; } = string.Empty;
    public string? Address    { get; init; }
    public string? Notes      { get; init; }

    /// <summary>True for an adult's own family of one ("Pays for self"). Hidden from the Families list.</summary>
    public bool    SelfPaying { get; init; }

    public List<GuardianModel> Guardians { get; init; } = [];

    // ── Audit (set by controller, not from request body) ─────────
    public string  CreatedByEmail  { get; set; } = string.Empty;
    public string  CreatedByName   { get; set; } = string.Empty;
    public string? ModifiedByEmail { get; set; }
    public string? ModifiedByName  { get; set; }
}

public sealed record GuardianModel
{
    public string               Name      { get; init; } = string.Empty;
    public GuardianRelationEnum Relation  { get; init; } = GuardianRelationEnum.Other;

    /// <summary>Any format: <c>+962 79…</c>, <c>00962 79…</c> and <c>079…</c> are stored as <c>079…</c>.</summary>
    public string               Phone     { get; init; } = string.Empty;
    public string?              Email     { get; init; }
    public bool                 IsPrimary { get; init; }
}
