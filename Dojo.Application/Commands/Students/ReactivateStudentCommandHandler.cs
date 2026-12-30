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

public sealed record ReactivateStudentCommand(ReactivateStudentModel Model) : ICommand<StudentDto>;

/// <summary>
/// Reactivates a frozen student, who resumes the clock from the days snapshotted at freeze time.
/// An inactive (expired) student is rejected: renewing goes through checkout.
/// </summary>
internal sealed class ReactivateStudentCommandHandler : ICommandHandler<ReactivateStudentCommand, StudentDto>
{
    private readonly IStudentRepository            _studentRepository;
    private readonly IStudentActivityLogRepository _activityLogRepository;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly IEnrollmentRepository         _enrollments;
    private readonly IStudentFreezeRepository      _freezes;
    private readonly TimeProvider                  _time;
    private readonly ILogger<ReactivateStudentCommandHandler> _logger;

    public ReactivateStudentCommandHandler(
        IStudentRepository            studentRepository,
        IStudentActivityLogRepository activityLogRepository,
        IUnitOfWork                   unitOfWork,
        IEnrollmentRepository         enrollments,
        IStudentFreezeRepository      freezes,
        TimeProvider                  time,
        ILogger<ReactivateStudentCommandHandler> logger)
    {
        _studentRepository      = studentRepository;
        _activityLogRepository  = activityLogRepository;
        _unitOfWork             = unitOfWork;
        _enrollments            = enrollments;
        _freezes                = freezes;
        _time                   = time;
        _logger                 = logger;
    }

    public async Task<Result<StudentDto>> Handle(ReactivateStudentCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("ReactivateStudent: starting for student {StudentId}", model.StudentId);

        var student = await _studentRepository.GetByIdIncludingDeletedAsync(model.StudentId, cancellationToken);
        if (student is null)
        {
            _logger.LogInformation("ReactivateStudent: student {StudentId} not found", model.StudentId);
            return Result.Failure<StudentDto>(StudentErrors.NotFound);
        }

        _logger.LogInformation("ReactivateStudent: student {StudentId} is currently {Status}", student.Id, (StudentStatusEnum)student.StatusId);

        switch ((StudentStatusEnum)student.StatusId)
        {
            case StudentStatusEnum.Active:
                _logger.LogInformation("ReactivateStudent: student {StudentId} already active", student.Id);
                return Result.Failure<StudentDto>(StudentErrors.AlreadyActive);

            case StudentStatusEnum.Frozen:
                // startDate is the day the student is back. Every date from the freeze day on moves by the days away.
                var today = BusinessClock.Today(_time);
                var from  = student.FrozenOn ?? today;
                if (model.StartDate < from || model.StartDate > today)
                    return Result.Failure<StudentDto>(StudentErrors.ReturnDateInvalid);

                await ReturnFromFreezeAsync(student, from, model, cancellationToken);
                break;

            default: // Inactive: the subscription ended. A new period is sold through checkout, with an invoice.
                _logger.LogInformation("ReactivateStudent: rejected — student {StudentId} has to renew through checkout", student.Id);
                return Result.Failure<StudentDto>(StudentErrors.RenewThroughCheckout);
        }

        student.StatusId              = (short)StudentStatusEnum.Active;
        student.FrozenOn              = null;
        student.FrozenByEmail         = null;
        student.FrozenByName          = null;
        student.FreezeReason          = null;
        student.FreezeNote            = null;
        student.RemainingDurationDays = null;
        student.ModifiedOn            = DateTimeOffset.UtcNow;
        student.ModifiedByEmail       = model.ModifiedByEmail;
        student.ModifiedByName        = model.ModifiedByName;

        _studentRepository.Update(student);

        _logger.LogInformation("ReactivateStudent: writing activity log entry");
        _activityLogRepository.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.Reactivated, $"Student {student.FullName} was reactivated.",
            model.ModifiedByEmail, model.ModifiedByName));

        _logger.LogInformation("ReactivateStudent: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ReactivateStudent: succeeded — student {StudentId} reactivated", student.Id);
        return Result.Success(student.ToDto());
    }

    /// <summary>Money never changes here: no invoice, price or payment is touched.</summary>
    private async Task ReturnFromFreezeAsync(
        Student student, DateOnly from, ReactivateStudentModel model, CancellationToken cancellationToken)
    {
        var days = model.StartDate.DayNumber - from.DayNumber;

        foreach (var subscription in await _enrollments.GetActiveByStudentsAsync([student.Id], cancellationToken))
        {
            if (subscription.StartDate >= from)
                subscription.StartDate = subscription.StartDate.AddDays(days);
            if (subscription.EndDate >= from)
            {
                subscription.EndDate     = subscription.EndDate.AddDays(days);
                subscription.FreezeDays += days;
            }
        }

        if (student.StartDate >= from)
            student.StartDate = student.StartDate.AddDays(days);
        if (student.EndDate is { } end && end >= from)
            student.EndDate = end.AddDays(days);

        var freeze = (await _freezes.GetByStudentAsync(student.Id, cancellationToken)).FirstOrDefault(f => f.BackOn is null);
        if (freeze is null) // frozen before the history existed
        {
            freeze = new StudentFreeze
            {
                TenantId      = student.TenantId,
                BranchId      = student.BranchId,
                StudentId     = student.Id,
                FromDate      = from,
                Reason        = student.FreezeReason ?? FreezeReasonEnum.Other,
                Note          = student.FreezeNote,
                FrozenByEmail = student.FrozenByEmail,
                FrozenByName  = student.FrozenByName,
                CreatedOn     = DateTimeOffset.UtcNow
            };
            _freezes.Add(freeze);
        }

        freeze.BackOn      = model.StartDate;
        freeze.Days        = days;
        freeze.BackByEmail = model.ModifiedByEmail;
        freeze.BackByName  = model.ModifiedByName;
    }
}
