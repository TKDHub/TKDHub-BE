using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>One freeze of a student: from the day it started until the day they came back.</summary>
public sealed class StudentFreeze : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid BranchId  { get; set; }
    [Searchable] public Guid StudentId { get; set; }

    [Searchable] public DateOnly  FromDate { get; set; }

    /// <summary>The day the student was back. Empty while still frozen.</summary>
    [Searchable] public DateOnly? BackOn   { get; set; }

    /// <summary>Days the subscription dates moved by.</summary>
    public int? Days { get; set; }

    public FreezeReasonEnum Reason { get; set; }
    public string?          Note   { get; set; }

    public string? FrozenByEmail { get; set; }
    public string? FrozenByName  { get; set; }
    public string? BackByEmail   { get; set; }
    public string? BackByName    { get; set; }
}
