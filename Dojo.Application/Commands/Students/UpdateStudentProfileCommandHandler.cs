using Dojo.Application.Dtos.Students;
using Dojo.Application.Mappings.Students;
using Dojo.Application.Models.Student;
using Dojo.Domain.Constants;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Students;

public sealed record UpdateStudentProfileCommand(UpdateStudentProfileModel Model) : ICommand<StudentDto>;

/// <summary>
/// Edit profile (docs §6): personal, contact, health, uniform and notes. Owner, and the branch's manager. Subscription
/// dates and prices, invoices and payments are never edited from the profile: they have their own flows (void and redo).
/// The duplicate check (same name and date of birth) runs on edit too.
/// </summary>
internal sealed class UpdateStudentProfileCommandHandler : ICommandHandler<UpdateStudentProfileCommand, StudentDto>
{
    private readonly IStudentRepository            _students;
    private readonly IStudentActivityLogRepository _activityLog;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly ILogger<UpdateStudentProfileCommandHandler> _logger;

    public UpdateStudentProfileCommandHandler(
        IStudentRepository students,
        IStudentActivityLogRepository activityLog,
        IUnitOfWork unitOfWork,
        ILogger<UpdateStudentProfileCommandHandler> logger)
    {
        _students    = students;
        _activityLog = activityLog;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<StudentDto>> Handle(UpdateStudentProfileCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("UpdateStudentProfile: starting for student {StudentId}", model.StudentId);

        if (model.StudentId is null)
            return Fail("student id missing", StudentErrors.NotFound);

        var oneField = !string.IsNullOrWhiteSpace(model.FullName);
        if (oneField)
        {
            var (first, last) = StudentDetailsRules.SplitName(model.FullName!);
            model = model with { FirstName = first, LastName = last };
        }

        if (string.IsNullOrWhiteSpace(model.FirstName))
            return Fail("first name missing", StudentErrors.FirstNameRequired);
        if (!oneField && string.IsNullOrWhiteSpace(model.LastName))
            return Fail("last name missing", StudentErrors.LastNameRequired);

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (model.DateOfBirth >= today || model.DateOfBirth.Year < 1900)
            return Fail("date of birth invalid", StudentErrors.DateOfBirthInvalid);

        if (!Enum.TryParse<GenderEnum>(model.Gender, ignoreCase: true, out var genderCheck) || !Enum.IsDefined(genderCheck))
            return Fail("gender invalid", StudentErrors.GenderInvalid);

        var phone = PhoneNumbers.Normalize(model.PhoneNumber);
        if (!string.IsNullOrEmpty(phone) && !PhoneNumbers.IsValid(phone))
            return Fail("phone invalid", FamilyErrors.PhoneInvalid);

        var student = await _students.GetByIdIncludingDeletedAsync(model.StudentId.Value, cancellationToken);
        if (student is null)
            return Fail("student not found", StudentErrors.NotFound);

        if (await _students.ExistsByNameAndBirthAsync(model.FirstName, model.LastName, model.DateOfBirth, student.BranchId, student.Id, cancellationToken))
            return Fail("duplicate name and date of birth", StudentErrors.DuplicateStudent);

        var email = model.Email?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(email) && email != student.Email
            && await _students.ExistsByEmailAsync(email, student.Id, cancellationToken))
            return Fail("email already registered", StudentErrors.EmailAlreadyExists);

        student.FirstName         = model.FirstName.Trim();
        student.LastName          = model.LastName.Trim();
        student.NameAr            = Clean(model.NameAr);
        student.PhoneNumber       = phone;
        student.Email             = string.IsNullOrEmpty(email) ? null : email;
        student.DateOfBirth       = model.DateOfBirth;
        student.Gender            = Enum.TryParse<GenderEnum>(model.Gender, ignoreCase: true, out var gender) ? gender : student.Gender;
        student.FederationId      = Clean(model.FederationId);
        student.UniformSize       = Clean(model.UniformSize);
        student.MedicalConditions = Clean(model.MedicalConditions);
        student.Allergies         = Clean(model.Allergies);
        student.Medications       = Clean(model.Medications);
        student.Injuries          = Clean(model.Injuries);
        student.BloodType         = Clean(model.BloodType);
        student.EmergencyContact  = Clean(model.EmergencyContact);
        student.Notes             = Clean(model.Notes);
        student.ModifiedOn        = DateTimeOffset.UtcNow;
        student.ModifiedByEmail   = model.ModifiedByEmail;
        student.ModifiedByName    = model.ModifiedByName;

        _students.Update(student);

        _activityLog.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.Updated, $"Student {student.FullName}'s profile was updated.",
            model.ModifiedByEmail ?? string.Empty, model.ModifiedByName ?? string.Empty));

        _logger.LogInformation("UpdateStudentProfile: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("UpdateStudentProfile: succeeded — student {StudentId} updated", student.Id);
        return Result.Success(student.ToDto());
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Result<StudentDto> Fail(string why, Error error)
    {
        _logger.LogInformation("UpdateStudentProfile: rejected — {Why}", why);
        return Result.Failure<StudentDto>(error);
    }
}
