using Shared.Domain.Primitives;

namespace Dojo.Domain.Entities;

/// <summary>
/// A save the app asked for with its own id. It is stored in the same transaction as the records it
/// created, so a repeat of the same id creates nothing and gets the first result back.
/// </summary>
public sealed class SavedRequest : AuditableEntity<Guid>
{
    public const string Payment       = "payment";
    public const string FamilyPayment = "familyPayment";
    public const string Expense       = "expense";
    public const string Student       = "student";

    public Guid   RequestId { get; set; }
    public string Operation { get; set; } = string.Empty;

    /// <summary>What was created: receipt numbers or an id, separated by commas.</summary>
    public string Result { get; set; } = string.Empty;

    public static SavedRequest For(Guid requestId, Guid tenantId, string operation, params string[] result) => new()
    {
        TenantId  = tenantId,
        RequestId = requestId,
        Operation = operation,
        Result    = string.Join(',', result),
        CreatedOn = DateTimeOffset.UtcNow
    };
}
