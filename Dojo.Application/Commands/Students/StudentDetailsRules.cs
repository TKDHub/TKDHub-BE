using Dojo.Domain.Constants;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Students;

internal static class StudentDetailsRules
{
    /// <summary>"Omar Khaled Al Masri" → "Omar" and "Khaled Al Masri". One word has an empty last name.</summary>
    public static (string First, string Last) SplitName(string fullName)
    {
        var words = fullName.Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        return words.Length == 0 ? (string.Empty, string.Empty) : (words[0], string.Join(' ', words.Skip(1)));
    }

    public static Error? CheckMeasurements(decimal? weightKg, decimal? heightCm, DateOnly? measuredOn, DateOnly today)
    {
        if (weightKg is < 5 or > 300 || heightCm is < 50 or > 250)
            return StudentErrors.MeasurementInvalid;

        return measuredOn > today ? StudentErrors.MeasurementDateInvalid : null;
    }
}
