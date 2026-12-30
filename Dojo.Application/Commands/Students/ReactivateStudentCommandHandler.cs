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
    private readonly ILogger<ReactivateStudentCommandHandler> _logger;

    public ReactivateStudentCommandHandler(
        IStudentRepository            studentRepository,
        IStudentActivityLogRepository activityLogRepository,
        IUnitOfWork                   unitOfWork,
        ILogger<ReactivateStudentCommandHandler> logger)
    {
        _studentRepository      = studentRepository;
        _activityLogRepository  = activityLogRepository;
        _unitOfWork             = unitOfWork;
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
                // Resume the paused clock: the days left at freeze time now count forward
                // from the new start date.
                _logger.LogInformation("ReactivateStudent: resuming frozen clock for student {StudentId} with {RemainingDays} day(s) left",
                    student.Id, student.RemainingDurationDays ?? 0);
                student.StartDate = model.StartDate;
                student.EndDate   = model.StartDate.AddDays(student.RemainingDurationDays ?? 0);
                break;

            default: // Inactive: the subscription ended. A new period is sold through checkout, with an invoice.
                _logger.LogInformation("ReactivateStudent: rejected — student {StudentId} has to renew through checkout", student.Id);
                return Result.Failure<StudentDto>(StudentErrors.RenewThroughCheckout);
        }

        student.StatusId              = (short)StudentStatusEnum.Active;
        student.FrozenOn              = null;
        student.FrozenByEmail         = null;
        student.FrozenByName          = null;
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
}
