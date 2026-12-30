namespace Dojo.Application.Dtos.Students;

public sealed record StudentFreezeDto
{
    public Guid      Id     { get; init; }
    public DateOnly  From   { get; init; }
    public DateOnly? BackOn { get; init; }
    public int?      Days   { get; init; }
    public string    Reason { get; init; } = string.Empty;
    public string?   Note   { get; init; }

    public string? FrozenByEmail   { get; init; }
    public string? FrozenByName    { get; init; }
    public string? ReturnedByEmail { get; init; }
    public string? ReturnedByName  { get; init; }
}
