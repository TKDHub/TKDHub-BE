namespace Dojo.Application.Models.Student;

/// <summary>A student's latest weight and height. Send both empty to remove them.</summary>
public sealed record StudentMeasurementsModel
{
    public Guid StudentId { get; set; }

    public decimal? WeightKg { get; init; }
    public decimal? HeightCm { get; init; }

    /// <summary>Today when left out.</summary>
    public DateOnly? MeasuredOn { get; init; }

    public string? ModifiedByEmail { get; set; }
    public string? ModifiedByName  { get; set; }
}
