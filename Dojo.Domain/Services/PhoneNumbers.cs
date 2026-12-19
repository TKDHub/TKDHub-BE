namespace Dojo.Domain.Services;

/// <summary>
/// Phones are stored as digits only, in the local form (<c>0790000000</c>): <c>+962 79…</c> and <c>00962 79…</c>
/// become <c>079…</c> (docs/data-model.md, Students and families).
/// </summary>
public static class PhoneNumbers
{
    public const int MinDigits = 7;
    public const int MaxDigits = 15;

    public static string Normalize(string? phone)
    {
        if (string.IsNullOrWhiteSpace(phone))
            return string.Empty;

        var trimmed = phone.Trim();
        var international = trimmed.StartsWith('+');

        var digits = new string(trimmed.Where(char.IsDigit).ToArray());

        if (digits.StartsWith("00"))
        {
            international = true;
            digits = digits[2..];
        }

        // Jordan: +962 79… / 00962 79… → 079…
        if (international && digits.StartsWith("962") && digits.Length > 3)
            return "0" + digits[3..];

        return digits;
    }

    public static bool IsValid(string? phone)
    {
        var digits = Normalize(phone);
        return digits.Length is >= MinDigits and <= MaxDigits;
    }
}
