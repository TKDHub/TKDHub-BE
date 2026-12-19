namespace Dojo.Application.Dtos.Students;

public sealed class RankHistoryDto
{
    public Guid     Id     { get; init; }
    public string   Rank   { get; init; } = string.Empty;
    public DateOnly Date   { get; init; }

    /// <summary>Initial, Correction or Exam.</summary>
    public string   Source { get; init; } = string.Empty;
    public string?  Note   { get; init; }
    public string   By     { get; init; } = string.Empty;
}
