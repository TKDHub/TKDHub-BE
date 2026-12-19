namespace Dojo.Application.Dtos.Billing;

public sealed class AuditLogDto
{
    public Guid    Id         { get; init; }
    public Guid?   BranchId   { get; init; }
    public string  Action     { get; init; } = string.Empty;
    public string  Entity     { get; init; } = string.Empty;
    public string  EntityId   { get; init; } = string.Empty;
    public string? Reason     { get; init; }
    public string? BeforeJson { get; init; }
    public string? AfterJson  { get; init; }
    public string  By         { get; init; } = string.Empty;
    public DateTimeOffset At  { get; init; }
}
