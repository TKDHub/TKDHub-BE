using Dojo.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>One entry of a student's belt history. Create-only: the first one is written at registration.</summary>
public sealed class StudentRankHistory : AuditableEntity<Guid>, IHasBranch
{
    [Searchable] public Guid BranchId  { get; set; }
    [Searchable] public Guid StudentId { get; set; }

    public BeltLevelEnum  Rank   { get; set; }
    public DateOnly       Date   { get; set; }
    public RankSourceEnum Source { get; set; }
    public string?        Note   { get; set; }

    public Student Student { get; set; } = null!;
}
