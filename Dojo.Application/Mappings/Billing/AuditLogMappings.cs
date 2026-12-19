using System.Text.Json;
using Dojo.Application.Dtos.Billing;
using Dojo.Domain.Entities;
using Shared.Domain.Enums;

namespace Dojo.Application.Mappings.Billing;

public static class AuditLogMappings
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>
    /// An append-only audit entry (docs/roles-and-permissions.md §4): what happened, to what, why, and the before and
    /// after values. Who and when are stamped on save from the signed-in user.
    /// </summary>
    public static AuditLogEntry NewEntry(
        Guid tenantId, Guid? branchId, string action, string entity, string entityId,
        string? reason, object? before, object? after, string? actorEmail, string? actorName)
        => new()
        {
            TenantId       = tenantId,
            BranchId       = branchId,
            Action         = action,
            Entity         = entity,
            EntityId       = entityId,
            Reason         = reason,
            BeforeJson     = before is null ? null : JsonSerializer.Serialize(before, Json),
            AfterJson      = after  is null ? null : JsonSerializer.Serialize(after, Json),
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = actorEmail ?? string.Empty,
            CreatedByName  = actorName ?? string.Empty
        };

    public static AuditLogDto ToDto(this AuditLogEntry entry)
        => new()
        {
            Id         = entry.Id,
            BranchId   = entry.BranchId,
            Action     = entry.Action,
            Entity     = entry.Entity,
            EntityId   = entry.EntityId,
            Reason     = entry.Reason,
            BeforeJson = entry.BeforeJson,
            AfterJson  = entry.AfterJson,
            By         = string.IsNullOrWhiteSpace(entry.CreatedByName) ? entry.CreatedByEmail : entry.CreatedByName,
            At         = entry.CreatedOn
        };
}
