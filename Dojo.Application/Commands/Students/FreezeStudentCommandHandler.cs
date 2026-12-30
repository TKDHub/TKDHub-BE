using Dojo.Domain.Services;
using Dojo.Domain.Entities;
using Dojo.Application.Dtos.Students;
using Dojo.Application.Mappings.Students;
using Dojo.Application.Models.Student;
using Dojo.Domain.Constants;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Students;

public sealed record FreezeStudentCommand(FreezeStudentModel Model) : ICommand<StudentDto>;

/// <summary>
/// Pauses a student's membership. The days remaining until their original EndDate are
/// snapshotted so a future unfreeze can resume the clock from exactly where it left off,
/// rather than losing that remaining time.
/// </summary>
internal sealed class FreezeStudentCommandHandler : ICommandHandler<FreezeStudentCommand, StudentDto>
{
    public const int MaxDaysBack   = 7;
    public const int MaxNoteLength = 300;

    private readonly IStudentRepository            _studentRepository;
    private readonly IStudentActivityLogRepository _activityLogRepository;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly IEnrollmentRepository         _enrollments;
    private readonly IStudentFreezeRepository      _freezes;
    private readonly TimeProvider                  _time;
    private readonly ILogger<FreezeStudentCommandHandler> _logger;

    public FreezeStudentCommandHandler(
        IStudentRepository            studentRepository,
        IStudentActivityLogRepository activityLogRepository,
        IUnitOfWork                   unitOfWork,
        IEnrollmentRepository         enrollments,
        IStudentFreezeRepository      freezes,
        TimeProvider                  time,
        ILogger<FreezeStudentCommandHandler> logger)
    {
        _studentRepository      = studentRepository;
        _activityLogRepository  = activityLogRepository;
        _unitOfWork             = unitOfWork;
        _enrollments            = enrollments;
        _freezes                = freezes;
        _time                   = time;
        _logger                 = logger;
    }

    public async Task<Result<StudentDto>> Handle(FreezeStudentCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("FreezeStudent: starting for student {StudentId}", request.Model.StudentId);

        var model = request.Model;

        var student = await _studentRepository.GetByIdNotDeletedAsync(model.StudentId, cancellationToken);
        if (student is null)
            return Fail("student not found", StudentErrors.NotFound);
        if (student.StatusId == (short)StudentStatusEnum.Frozen)
            return Fail("already frozen", StudentErrors.AlreadyFrozen);
        if (student.EndDate is null)
            return Fail("no subscription", StudentErrors.NoSubscription);

        var today = BusinessClock.Today(_time);
        var from  = model.StartDate ?? today;
        if (from > today || from < today.AddDays(-MaxDaysBack))
            return Fail("freeze day out of range", StudentErrors.FreezeDateInvalid);

        if (!Enum.TryParse<FreezeReasonEnum>(model.Reason ?? nameof(FreezeReasonEnum.Other), ignoreCase: true, out var reason)
            || !Enum.IsDefined(reason))
            return Fail("reason invalid", StudentErrors.FreezeReasonInvalid);

        var note = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        if (note?.Length > MaxNoteLength)
            return Fail("note too long", StudentErrors.NoteTooLong);

        // Only a subscription that is running today. A renewal bought early is already on the student record,
        // so the subscriptions themselves are checked.
        var subscriptions = await _enrollments.GetActiveByStudentsAsync([student.Id], cancellationToken);
        var running = subscriptions.Count > 0
            ? subscriptions.Any(e => e.StartDate <= today && e.EndDate >= today)
            : student.StartDate <= today && student.EndDate >= today;
        if (!running || student.LeftOn is not null || student.StatusId == (short)StudentStatusEnum.Inactive)
            return Fail("no running subscription", StudentErrors.NotRunning);

        // The subscription must have started by the freeze day too: otherwise its start would move into the
        // future and a student who is back would not be covered.
        var startedByThen = subscriptions.Count > 0
            ? subscriptions.Any(e => e.StartDate <= from && e.EndDate >= from)
            : student.StartDate <= from;
        if (!startedByThen)
            return Fail("before the subscription started", StudentErrors.FreezeDateInvalid);

        // Two freezes must not cover the same days, or those days would be given back twice.
        if ((await _freezes.GetByStudentAsync(student.Id, cancellationToken)).Any(f => f.BackOn > from))
            return Fail("overlaps the last freeze", StudentErrors.FreezeDateInvalid);

        var remainingDays = Math.Max(0, student.EndDate.Value.DayNumber - from.DayNumber);

        student.RemainingDurationDays = remainingDays;
        student.FrozenOn              = from;
        student.FrozenByEmail         = model.FrozenByEmail;
        student.FrozenByName          = model.FrozenByName;
        student.FreezeReason          = reason;
        student.FreezeNote            = note;
        student.StatusId              = (short)StudentStatusEnum.Frozen;
        student.ModifiedOn            = DateTimeOffset.UtcNow;
        student.ModifiedByEmail       = model.FrozenByEmail;
        student.ModifiedByName        = model.FrozenByName;

        _studentRepository.Update(student);
        _freezes.Add(new StudentFreeze
        {
            TenantId      = student.TenantId,
            BranchId      = student.BranchId,
            StudentId     = student.Id,
            FromDate      = from,
            Reason        = reason,
            Note          = note,
            FrozenByEmail = model.FrozenByEmail,
            FrozenByName  = model.FrozenByName,
            CreatedOn     = DateTimeOffset.UtcNow
        });

        _logger.LogInformation("FreezeStudent: writing activity log entry");
        _activityLogRepository.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.Frozen, $"Student {student.FullName} was frozen from {from:d MMM yyyy} ({reason}).",
            request.Model.FrozenByEmail, request.Model.FrozenByName));

        _logger.LogInformation("FreezeStudent: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("FreezeStudent: succeeded — student {StudentId} frozen", student.Id);
        return Result.Success(student.ToDto());
    }

    private Result<StudentDto> Fail(string why, Error error)
    {
        _logger.LogInformation("FreezeStudent: rejected — {Why}", why);
        return Result.Failure<StudentDto>(error);
    }
}
