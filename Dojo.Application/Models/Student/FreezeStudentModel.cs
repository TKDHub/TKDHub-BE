namespace Dojo.Application.Models.Student;

public sealed record FreezeStudentModel
{
    public Guid StudentId { get; set; }

    /// <summary>Today, or up to 7 days back. Today when left out.</summary>
    public DateOnly? StartDate { get; init; }

    /// <summary><c>Travel</c>, <c>Injury</c>, <c>Studies</c> or <c>Other</c> (the default).</summary>
    public string? Reason { get; init; }

    /// <summary>Optional, up to 300 characters.</summary>
    public string? Note { get; init; }

    // ── Audit (set by controller, not from request body) ─────────
    public string FrozenByEmail { get; set; } = string.Empty;
    public string FrozenByName  { get; set; } = string.Empty;
}
