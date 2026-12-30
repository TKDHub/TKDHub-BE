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

public sealed record SetStudentMeasurementsCommand(StudentMeasurementsModel Model) : ICommand<StudentDto>;

internal sealed class SetStudentMeasurementsCommandHandler(
    IStudentRepository students, IStudentActivityLogRepository activityLog, TimeProvider time, IUnitOfWork unitOfWork,
    ILogger<SetStudentMeasurementsCommandHandler> logger) : ICommandHandler<SetStudentMeasurementsCommand, StudentDto>
{
    public async Task<Result<StudentDto>> Handle(SetStudentMeasurementsCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var today = BusinessClock.Today(time);
        logger.LogInformation("SetStudentMeasurements: starting for student {StudentId}", model.StudentId);

        if (StudentDetailsRules.CheckMeasurements(model.WeightKg, model.HeightCm, model.MeasuredOn, today) is { } problem)
        {
            logger.LogInformation("SetStudentMeasurements: rejected — {Why}", problem.Code);
            return Result.Failure<StudentDto>(problem);
        }

        var student = await students.GetByIdNotDeletedAsync(model.StudentId, cancellationToken);
        if (student is null)
        {
            logger.LogInformation("SetStudentMeasurements: student {StudentId} not found", model.StudentId);
            return Result.Failure<StudentDto>(StudentErrors.NotFound);
        }

        var none = model.WeightKg is null && model.HeightCm is null;
        student.WeightKg        = model.WeightKg;
        student.HeightCm        = model.HeightCm;
        student.MeasuredOn      = none ? null : model.MeasuredOn ?? today;
        student.ModifiedOn      = DateTimeOffset.UtcNow;
        student.ModifiedByEmail = model.ModifiedByEmail;
        student.ModifiedByName  = model.ModifiedByName;

        students.Update(student);
        activityLog.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.Updated, $"Student {student.FullName}'s weight and height were updated.",
            model.ModifiedByEmail ?? string.Empty, model.ModifiedByName ?? string.Empty));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("SetStudentMeasurements: succeeded for student {StudentId}", student.Id);
        return Result.Success(student.ToDto());
    }
}

public sealed record RemoveStudentImageCommand(Guid StudentId, string ActorEmail, string ActorName) : ICommand<bool>;

/// <summary>Takes the photo off the student. The file stays in storage, as it does when a photo is replaced.</summary>
internal sealed class RemoveStudentImageCommandHandler(
    IStudentRepository students, IStudentActivityLogRepository activityLog, IUnitOfWork unitOfWork,
    ILogger<RemoveStudentImageCommandHandler> logger) : ICommandHandler<RemoveStudentImageCommand, bool>
{
    public async Task<Result<bool>> Handle(RemoveStudentImageCommand request, CancellationToken cancellationToken)
    {
        var student = await students.GetByIdNotDeletedAsync(request.StudentId, cancellationToken);
        if (student is null)
        {
            logger.LogInformation("RemoveStudentImage: student {StudentId} not found", request.StudentId);
            return Result.Failure<bool>(StudentErrors.NotFound);
        }

        if (student.ProfileImageUrl is null)
            return Result.Success(false);

        student.ProfileImageUrl = null;
        student.ModifiedOn      = DateTimeOffset.UtcNow;
        student.ModifiedByEmail = request.ActorEmail;
        student.ModifiedByName  = request.ActorName;

        students.Update(student);
        activityLog.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.Updated, $"Profile image was removed for {student.FullName}.",
            request.ActorEmail, request.ActorName));

        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("RemoveStudentImage: succeeded for student {StudentId}", student.Id);
        return Result.Success(true);
    }
}
