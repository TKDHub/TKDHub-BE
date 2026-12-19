using Dojo.Application.Models.Family;
using Dojo.Domain.Constants;
using Dojo.Domain.Services;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Families;

/// <summary>The family rules of docs/students-and-billing.md §4, shared by create, update and student registration.</summary>
internal static class FamilyRules
{
    /// <summary>Null when the family is valid, otherwise the first problem.</summary>
    public static Error? Validate(FamilyModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name) || model.Name.Trim().Length > 200)
            return FamilyErrors.NameRequired;

        if (model.Guardians.Count is < 1 or > 4)
            return FamilyErrors.GuardianRequired;

        if (model.Guardians.Any(g => string.IsNullOrWhiteSpace(g.Name)))
            return FamilyErrors.GuardianRequired;

        if (model.Guardians.Count(g => g.IsPrimary) != 1)
            return FamilyErrors.PrimaryRequired;

        var primary = model.Guardians.Single(g => g.IsPrimary);
        if (string.IsNullOrWhiteSpace(primary.Phone))
            return FamilyErrors.PrimaryPhoneRequired;

        // Other guardians' phones are optional, but a phone that is given must be usable.
        foreach (var guardian in model.Guardians)
        {
            if (!string.IsNullOrWhiteSpace(guardian.Phone) && !PhoneNumbers.IsValid(guardian.Phone))
                return FamilyErrors.PhoneInvalid;
        }

        return null;
    }
}
