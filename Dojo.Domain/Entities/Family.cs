using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// Who pays (docs/students-and-billing.md §4). Every student belongs to exactly one family; an adult who pays for
/// themselves gets a family of one (<see cref="SelfPaying"/>). One branch per family in v1: a brother at another
/// branch gets his own family. A family has no stored balance: it is calculated from the family's open invoices.
/// </summary>
public sealed class Family : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid    BranchId   { get; set; }
    [Searchable] public string  Name       { get; set; } = string.Empty;
    [Searchable] public bool    SelfPaying { get; set; }
    public string? Address { get; set; }
    public string? Notes   { get; set; }

    public ICollection<FamilyGuardian> Guardians { get; set; } = [];
    public ICollection<Student>        Students  { get; set; } = [];
}

/// <summary>A guardian of a family. The primary guardian's phone is required and is what staff search by.</summary>
public sealed class FamilyGuardian : AuditableEntity<Guid>, IHasBranch
{
    public Guid BranchId { get; set; }
    public Guid FamilyId { get; set; }

    [Searchable] public string               Name      { get; set; } = string.Empty;
    public GuardianRelationEnum              Relation  { get; set; }

    /// <summary>Digits only, in the local form (0790000000).</summary>
    [Searchable] public string               Phone     { get; set; } = string.Empty;
    public string?                           Email     { get; set; }
    public bool                              IsPrimary { get; set; }

    public Family Family { get; set; } = null!;
}
