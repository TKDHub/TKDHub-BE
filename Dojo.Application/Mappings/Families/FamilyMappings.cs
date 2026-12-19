using Dojo.Application.Dtos.Families;
using Dojo.Application.Models.Family;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Services;
using Shared.Domain.Enums;

namespace Dojo.Application.Mappings.Families;

public static class FamilyMappings
{
    public static FamilyDto ToDto(this Family family, bool includeStudents = false)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        return new FamilyDto
        {
            Id           = family.Id,
            TenantId     = family.TenantId,
            BranchId     = family.BranchId,
            Name         = family.Name,
            Address      = family.Address,
            Notes        = family.Notes,
            SelfPaying   = family.SelfPaying,
            PrimaryPhone = family.Guardians.FirstOrDefault(g => g.IsPrimary)?.Phone,
            Guardians    = family.Guardians
                .OrderByDescending(g => g.IsPrimary).ThenBy(g => g.Name)
                .Select(g => new GuardianDto
                {
                    Name      = g.Name,
                    Relation  = g.Relation.ToString(),
                    Phone     = g.Phone,
                    Email     = g.Email,
                    IsPrimary = g.IsPrimary
                }).ToList(),
            Students = includeStudents
                ? family.Students
                    .OrderBy(s => s.FirstName).ThenBy(s => s.LastName)
                    .Select(s => new FamilyStudentDto
                    {
                        Id                 = s.Id,
                        FullName           = s.FullName,
                        NameAr             = s.NameAr,
                        StudentNumberLabel = StudentStatusCalculator.FormatNumber(s.StudentNumber),
                        BeltLevel          = s.BeltLevel.ToString(),
                        SubscriptionStatus = StudentStatusCalculator.Compute(
                                                 s.EndDate, s.JoinedOn, s.LeftOn,
                                                 s.StatusId == (short)StudentStatusEnum.Frozen, today).ToString(),
                        MembershipEndDate  = s.EndDate,
                        HasBalanceDue      = s.HasBalanceDue
                    }).ToList()
                : null,
            CreatedOn  = family.CreatedOn,
            ModifiedOn = family.ModifiedOn
        };
    }

    public static Family ToEntity(this FamilyModel model, Guid branchId, Guid tenantId)
    {
        var family = new Family
        {
            BranchId       = branchId,
            TenantId       = tenantId,
            Name           = model.Name.Trim(),
            Address        = model.Address?.Trim(),
            Notes          = model.Notes?.Trim(),
            SelfPaying     = model.SelfPaying,
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.CreatedByEmail,
            CreatedByName  = model.CreatedByName
        };

        foreach (var guardian in model.Guardians)
            family.Guardians.Add(guardian.ToEntity(branchId, tenantId, model.CreatedByEmail, model.CreatedByName));

        return family;
    }

    public static FamilyGuardian ToEntity(this GuardianModel model, Guid branchId, Guid tenantId, string actorEmail, string actorName)
        => new()
        {
            BranchId       = branchId,
            TenantId       = tenantId,
            Name           = model.Name.Trim(),
            Relation       = model.Relation,
            Phone          = PhoneNumbers.Normalize(model.Phone),
            Email          = model.Email?.Trim().ToLowerInvariant(),
            IsPrimary      = model.IsPrimary,
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = actorEmail,
            CreatedByName  = actorName
        };

    /// <summary>Replaces the family's details and all of its guardians with the model's.</summary>
    public static Family ApplyUpdate(this Family family, FamilyModel model)
    {
        family.Name            = model.Name.Trim();
        family.Address         = model.Address?.Trim();
        family.Notes           = model.Notes?.Trim();
        family.ModifiedOn      = DateTimeOffset.UtcNow;
        family.ModifiedByEmail = model.ModifiedByEmail;
        family.ModifiedByName  = model.ModifiedByName;

        // A family has at most four guardians, so replacing them all is cheaper than diffing.
        family.Guardians.Clear();
        foreach (var guardian in model.Guardians)
            family.Guardians.Add(guardian.ToEntity(family.BranchId, family.TenantId, model.ModifiedByEmail ?? string.Empty, model.ModifiedByName ?? string.Empty));

        return family;
    }
}
