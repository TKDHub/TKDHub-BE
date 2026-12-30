using Dojo.Application.Commands.Families;
using Dojo.Application.Dtos.Students;
using Dojo.Application.Mappings.Families;
using Dojo.Application.Mappings.Students;
using Dojo.Application.Models.Family;
using Dojo.Application.Models.Student;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Exceptions;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Students;

public sealed record RegisterStudentCommand(RegisterStudentModel Model, Guid BranchId, Guid TenantId) : ICommand<StudentDto>;

/// <summary>
/// Registering is one transaction (docs/data-model.md): find or create the family, take the next student number from the
/// <c>students</c> counter, create the student, and add the first rank history entry. The photo is uploaded afterwards.
/// </summary>
internal sealed class RegisterStudentCommandHandler : ICommandHandler<RegisterStudentCommand, StudentDto>
{
    private readonly IStudentRepository            _students;
    private readonly IFamilyRepository             _families;
    private readonly IDocumentCounterRepository    _counters;
    private readonly IStudentRankHistoryRepository _rankHistory;
    private readonly IStudentActivityLogRepository _activityLog;
    private readonly IBillingSettingsRepository    _settings;
    private readonly IBranchService                _branchService;
    private readonly ISavedRequestRepository _requests;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly ILogger<RegisterStudentCommandHandler> _logger;

    public RegisterStudentCommandHandler(
        IStudentRepository students,
        IFamilyRepository families,
        IDocumentCounterRepository counters,
        IStudentRankHistoryRepository rankHistory,
        IStudentActivityLogRepository activityLog,
        IBillingSettingsRepository settings,
        IBranchService branchService,
        IUnitOfWork unitOfWork, ISavedRequestRepository requests,
        ILogger<RegisterStudentCommandHandler> logger)
    {
        _students      = students;
        _families      = families;
        _counters      = counters;
        _rankHistory   = rankHistory;
        _activityLog   = activityLog;
        _settings      = settings;
        _branchService = branchService;
        _requests = requests;
        _unitOfWork    = unitOfWork;
        _logger        = logger;
    }

    public async Task<Result<StudentDto>> Handle(RegisterStudentCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("RegisterStudent: starting for branch {BranchId}", request.BranchId);

        // Checked first: the duplicate-name check below would refuse the repeat.
        if (model.RequestId is { } requestId && await _requests.FindAsync(requestId, cancellationToken) is { } saved)
        {
            if (saved.Operation != SavedRequest.Student
                || await _students.GetByIdNotDeletedAsync(Guid.Parse(saved.Result), cancellationToken) is not { } first)
                return Fail("request id already used", RequestErrors.AlreadyUsed);

            _logger.LogInformation("RegisterStudent: request already saved as {StudentId}", first.Id);
            return Result.Success(first.ToDto());
        }

        if (request.BranchId == Guid.Empty)
            return Fail("branch id empty", StudentErrors.BranchRequired);

        var branch = await _branchService.GetBranchAsync(request.BranchId, cancellationToken);
        if (branch is null)
            return Fail("branch not found", StudentErrors.BranchNotFound);

        if (branch.TenantId != request.TenantId)
            return Fail("branch belongs to another tenant", StudentErrors.TenantBranchMismatch);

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

        if (StudentDetailsRules.CheckMeasurements(model.WeightKg, model.HeightCm, model.MeasuredOn, today) is { } measurement)
            return Fail("measurements invalid", measurement);
        if (!Enum.TryParse<BeltLevelEnum>(model.BeltLevel, ignoreCase: true, out var belt) || !Enum.IsDefined(belt))
            return Fail("rank invalid", StudentErrors.RankInvalid);

        if (!Enum.TryParse<GenderEnum>(model.Gender, ignoreCase: true, out var genderCheck) || !Enum.IsDefined(genderCheck))
            return Fail("gender invalid", StudentErrors.GenderInvalid);

        var phone = PhoneNumbers.Normalize(model.PhoneNumber);
        if (!string.IsNullOrEmpty(phone) && !PhoneNumbers.IsValid(phone))
            return Fail("phone invalid", FamilyErrors.PhoneInvalid);

        // ── Duplicate check: the same name and date of birth at this branch ────────────────────────
        if (await _students.ExistsByNameAndBirthAsync(model.FirstName, model.LastName, model.DateOfBirth, request.BranchId, null, cancellationToken))
            return Fail("duplicate name and date of birth", StudentErrors.DuplicateStudent);

        if (!string.IsNullOrWhiteSpace(model.Email) && await _students.ExistsByEmailAsync(model.Email, null, cancellationToken))
            return Fail("email already registered", StudentErrors.EmailAlreadyExists);

        // ── The family ──────────────────────────────────────────────────────────────────────────────
        var (family, familyError) = await ResolveFamilyAsync(request with { Model = model }, phone, cancellationToken);
        if (familyError is not null)
            return Fail($"family — {familyError.Code}", familyError);

        // ── The student number, taken inside this transaction ──────────────────────────────────────
        var counter = await _counters.GetOrCreateAsync(DocumentCounter.StudentsKey, cancellationToken);
        var number  = counter.Next;
        counter.Next = number + 1;

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        var joinedOn = model.JoinedOn ?? today;

        var student = new Student
        {
            Id                = Guid.CreateVersion7(),
            WeightKg          = model.WeightKg,
            HeightCm          = model.HeightCm,
            MeasuredOn        = model.WeightKg is null && model.HeightCm is null ? null : model.MeasuredOn ?? today,
            BranchId          = request.BranchId,
            TenantId          = request.TenantId,
            FamilyId          = family.Id,
            Family            = family,
            StudentNumber     = number,
            FirstName         = model.FirstName.Trim(),
            LastName          = model.LastName.Trim(),
            NameAr            = Clean(model.NameAr),
            Email             = model.Email?.Trim().ToLowerInvariant() is { Length: > 0 } email ? email : null,
            PhoneNumber       = phone,
            DateOfBirth       = model.DateOfBirth,
            Gender            = Enum.TryParse<GenderEnum>(model.Gender, ignoreCase: true, out var gender) ? gender : GenderEnum.Other,
            JoinedOn          = joinedOn,
            StartDate         = joinedOn,
            EndDate           = null,                 // no subscription until checkout
            SubscriptionPlanId = null,
            BeltLevel         = belt,
            Price             = 0m,
            Currency          = currency,
            DurationMonths    = 0,
            ProfileImageUrl   = Clean(model.ProfileImageUrl),
            EmergencyContact  = Clean(model.EmergencyContact),
            MedicalConditions = Clean(model.MedicalConditions),
            Allergies         = Clean(model.Allergies),
            Medications       = Clean(model.Medications),
            Injuries          = Clean(model.Injuries),
            BloodType         = Clean(model.BloodType),
            FederationId      = Clean(model.FederationId),
            UniformSize       = Clean(model.UniformSize),
            Notes             = Clean(model.Notes),
            StatusId          = (short)StudentStatusEnum.Active,
            CreatedOn         = DateTimeOffset.UtcNow,
            CreatedByEmail    = model.CreatedByEmail,
            CreatedByName     = model.CreatedByName
        };

        _students.Add(student);

        _rankHistory.Add(new StudentRankHistory
        {
            TenantId       = request.TenantId,
            BranchId       = request.BranchId,
            Student        = student,
            Rank           = belt,
            Date           = joinedOn,
            Source         = RankSourceEnum.Initial,
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.CreatedByEmail,
            CreatedByName  = model.CreatedByName
        });

        _activityLog.Add(StudentActivityLogMappings.NewLog(
            request.TenantId, request.BranchId, student.Id,
            StudentActivityType.Created, $"Student {student.FullName} was registered as {StudentStatusCalculator.FormatNumber(number)}.",
            model.CreatedByEmail, model.CreatedByName));

        if (model.RequestId is { } newRequestId)
            _requests.Add(SavedRequest.For(newRequestId, request.TenantId, SavedRequest.Student, student.Id.ToString()));

        _logger.LogInformation("RegisterStudent: saving changes (student number {Number})", number);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Another registration took the same number at the same moment.
            _logger.LogWarning("RegisterStudent: student number {Number} was taken by another request", number);
            return Result.Failure<StudentDto>(StudentErrors.CounterBusy);
        }

        _logger.LogInformation("RegisterStudent: succeeded — student {StudentId} registered as number {Number}", student.Id, number);
        return Result.Success(student.ToDto());
    }

    private async Task<(Family Family, Error? Error)> ResolveFamilyAsync(
        RegisterStudentCommand request, string studentPhone, CancellationToken cancellationToken)
    {
        var model = request.Model;

        // An existing family, found by phone.
        if (model.FamilyId is { } familyId)
        {
            var existing = await _families.GetByIdAsync(familyId, cancellationToken);
            if (existing is null)
                return (null!, StudentErrors.FamilyNotFound);

            // One branch per family in v1: a brother at another branch gets his own family.
            if (existing.BranchId != request.BranchId)
                return (null!, StudentErrors.FamilyBranchMismatch);

            return (existing, null);
        }

        FamilyModel familyModel;

        if (model.PaysForSelf)
        {
            // An adult who pays for themselves: a family of one, created automatically.
            if (string.IsNullOrEmpty(studentPhone))
                return (null!, FamilyErrors.PrimaryPhoneRequired);

            var fullName = $"{model.FirstName.Trim()} {model.LastName.Trim()}".Trim();
            familyModel = new FamilyModel
            {
                Name       = fullName,
                SelfPaying = true,
                Guardians  =
                [
                    new GuardianModel
                    {
                        Name      = fullName,
                        Relation  = GuardianRelationEnum.Self,
                        Phone     = studentPhone,
                        Email     = model.Email,
                        IsPrimary = true
                    }
                ],
                CreatedByEmail = model.CreatedByEmail,
                CreatedByName  = model.CreatedByName
            };
        }
        else
        {
            if (model.NewFamily is null)
                return (null!, StudentErrors.FamilyRequired);

            familyModel = model.NewFamily with { CreatedByEmail = model.CreatedByEmail, CreatedByName = model.CreatedByName };
        }

        if (FamilyRules.Validate(familyModel) is { } problem)
            return (null!, problem);

        var family = familyModel.ToEntity(request.BranchId, request.TenantId);
        _families.Add(family);
        return (family, null);
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Result<StudentDto> Fail(string why, Error error)
    {
        _logger.LogInformation("RegisterStudent: rejected — {Why}", why);
        return Result.Failure<StudentDto>(error);
    }
}
