using Dojo.Application.Dtos.Students;
using Dojo.Application.Models.Student;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Services;
using Shared.Domain.Enums;

namespace Dojo.Application.Mappings.Students;

public static class StudentMappings
{
    public static List<StudentDto> ToListDtos(this IEnumerable<Student> students)
        => students.Select(s => s.ToDto()).ToList();

    public static StudentDto ToDto(this Student student)
        => new()
        {
            Id                   = student.Id,
            TenantId             = student.TenantId,
            BranchId             = student.BranchId,
            FamilyId             = student.FamilyId,
            StudentNumber        = student.StudentNumber,
            StudentNumberLabel   = StudentStatusCalculator.FormatNumber(student.StudentNumber),
            FirstName            = student.FirstName,
            LastName             = student.LastName,
            FullName             = student.FullName,
            NameAr               = student.NameAr,
            Email                = student.Email,
            PhoneNumber          = student.PhoneNumber,
            DateOfBirth          = student.DateOfBirth,
            Gender               = student.Gender.ToString(),
            JoinedOn             = student.JoinedOn,
            StartDate            = student.StartDate,
            EndDate              = student.EndDate,
            BeltLevel            = student.BeltLevel.ToString(),
            SubscriptionPlanId   = student.SubscriptionPlanId,
            SubscriptionPlanName = student.SubscriptionPlan?.Name ?? student.CurrentPlanName ?? string.Empty,
            CurrentEnrollmentId  = student.CurrentEnrollmentId,
            CurrentPlanName      = student.CurrentPlanName,
            HasBalanceDue        = student.HasBalanceDue,
            Price                = student.Price,
            Currency             = student.Currency,
            DurationMonths       = student.DurationMonths,
            ProfileImageUrl      = student.ProfileImageUrl,
            EmergencyContact     = student.EmergencyContact,
            MedicalConditions    = student.MedicalConditions,
            Allergies            = student.Allergies,
            Medications          = student.Medications,
            Injuries             = student.Injuries,
            BloodType            = student.BloodType,
            MedicalAlert         = HasMedicalAlert(student),
            FederationId         = student.FederationId,
            UniformSize          = student.UniformSize,
            Notes                = student.Notes,
            LeftOn               = student.LeftOn,
            LeftReason           = student.LeftReason?.ToString(),
            LeftNote             = student.LeftNote,
            Status               = ((StudentStatusEnum)student.StatusId).ToString(),
            SubscriptionStatus   = StudentStatusCalculator.Compute(
                                       student.EndDate,
                                       student.JoinedOn,
                                       student.LeftOn,
                                       student.StatusId == (short)StudentStatusEnum.Frozen,
                                       DateOnly.FromDateTime(DateTime.UtcNow)).ToString(),
            FrozenOn             = student.FrozenOn,
            FrozenByEmail        = student.FrozenByEmail,
            FrozenByName         = student.FrozenByName,
            RemainingDurationDays = student.RemainingDurationDays,
            FrozenSince          = student.FrozenOn,
            FreezeReason         = student.FreezeReason?.ToString(),
            FreezeNote           = student.FreezeNote,
            WeightKg             = student.WeightKg,
            HeightCm             = student.HeightCm,
            MeasuredOn           = student.MeasuredOn
        };

    /// <summary>Anything filled in on the health fields shows the red Medical alert chip.</summary>
    public static bool HasMedicalAlert(Student student)
        => !string.IsNullOrWhiteSpace(student.MedicalConditions)
        || !string.IsNullOrWhiteSpace(student.Allergies)
        || !string.IsNullOrWhiteSpace(student.Medications)
        || !string.IsNullOrWhiteSpace(student.Injuries);

    public static Student ToEntity(this StudentModel model, Guid branchId, Guid tenantId)
        => new()
        {
            BranchId           = branchId,
            TenantId           = tenantId,
            FirstName          = model.FirstName.Trim(),
            LastName           = model.LastName.Trim(),
            Email              = model.Email?.Trim().ToLowerInvariant(),
            PhoneNumber        = model.PhoneNumber.Trim(),
            DateOfBirth        = model.DateOfBirth,
            Gender             = Enum.TryParse<GenderEnum>(model.Gender, ignoreCase: true, out var gender) ? gender : GenderEnum.Other,
            JoinedOn           = model.StartDate,
            StartDate          = model.StartDate,
            EndDate            = model.StartDate.AddMonths(model.DurationMonths),
            BeltLevel          = Enum.TryParse<BeltLevelEnum>(model.BeltLevel, ignoreCase: true, out var belt) ? belt : BeltLevelEnum.White,
            SubscriptionPlanId = model.SubscriptionPlanId,
            Price              = model.Price,
            Currency           = model.Currency,
            DurationMonths     = model.DurationMonths,
            ProfileImageUrl    = model.ProfileImageUrl?.Trim(),
            EmergencyContact   = model.EmergencyContact?.Trim(),
            StatusId           = (short)StudentStatusEnum.Active,
            CreatedOn          = DateTimeOffset.UtcNow,
            CreatedByEmail     = model.CreatedByEmail,
            CreatedByName      = model.CreatedByName
        };

    public static Student ApplyUpdate(this Student student, StudentModel model)
    {
        student.FirstName          = model.FirstName.Trim();
        student.LastName           = model.LastName.Trim();
        student.Email              = model.Email?.Trim().ToLowerInvariant();
        student.PhoneNumber        = model.PhoneNumber.Trim();
        student.DateOfBirth        = model.DateOfBirth;
        student.Gender             = Enum.TryParse<GenderEnum>(model.Gender, ignoreCase: true, out var gender) ? gender : student.Gender;
        student.StartDate          = model.StartDate;
        // DurationMonths is frozen at registration (see below), so EndDate is re-derived from
        // the student's existing duration, not the model's — which the client doesn't control here.
        student.EndDate            = model.StartDate.AddMonths(student.DurationMonths);
        student.BeltLevel          = Enum.TryParse<BeltLevelEnum>(model.BeltLevel, ignoreCase: true, out var belt) ? belt : student.BeltLevel;
        student.SubscriptionPlanId = model.SubscriptionPlanId;
        // Only overwrite when a new image URL was supplied; null means "no change"
        if (model.ProfileImageUrl is not null)
            student.ProfileImageUrl = model.ProfileImageUrl.Trim();
        student.EmergencyContact   = model.EmergencyContact?.Trim();
        student.ModifiedOn         = DateTimeOffset.UtcNow;
        student.ModifiedByEmail    = model.ModifiedByEmail;
        student.ModifiedByName     = model.ModifiedByName;
        // Price and Currency are intentionally NOT updated here — they are frozen at registration
        return student;
    }
}
