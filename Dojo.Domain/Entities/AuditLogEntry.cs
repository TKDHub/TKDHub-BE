using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// An append-only record of a sensitive action: voids, discounts above the reason's default, transfers, family changes,
/// archives, rank corrections, plan price changes (docs/roles-and-permissions.md §4). Who and when come from the
/// inherited CreatedOn / CreatedBy fields. Never edited or deleted. Owner reads.
/// </summary>
public sealed class AuditLogEntry : AuditableEntity<Guid>
{
    [Searchable] public Guid?   BranchId   { get; set; }
    [Searchable] public string  Action     { get; set; } = string.Empty;
    [Searchable] public string  Entity     { get; set; } = string.Empty;
    [Searchable] public string  EntityId   { get; set; } = string.Empty;
    public string? Reason     { get; set; }
    public string? BeforeJson { get; set; }
    public string? AfterJson  { get; set; }
}
