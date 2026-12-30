using Dojo.Domain.Services;
using Dojo.Application.Dtos.Students;
using Dojo.Application.Mappings.Billing;
using Dojo.Application.Mappings.Students;
using Dojo.Application.Models.Student;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Students;

// ── Mark as left ────────────────────────────────────────────────────────────────────────────────────
public sealed record MarkStudentLeftCommand(MarkStudentLeftModel Model) : ICommand<StudentDto>;

/// <summary>
/// "Mark as left" (docs §6): a reason (Stopped training by default) and an optional note. Nothing is deleted. Not while
/// frozen: unfreeze first. Owner, and the branch's manager.
/// </summary>
internal sealed class MarkStudentLeftCommandHandler : ICommandHandler<MarkStudentLeftCommand, StudentDto>
{
    private readonly IStudentRepository            _students;
    private readonly IStudentActivityLogRepository _activityLog;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly TimeProvider                  _time;
    private readonly ILogger<MarkStudentLeftCommandHandler> _logger;

    public MarkStudentLeftCommandHandler(
        IStudentRepository students, IStudentActivityLogRepository activityLog, IUnitOfWork unitOfWork, TimeProvider time,
        ILogger<MarkStudentLeftCommandHandler> logger)
    {
        _students    = students;
        _activityLog = activityLog;
        _unitOfWork  = unitOfWork;
        _time        = time;
        _logger      = logger;
    }

    public async Task<Result<StudentDto>> Handle(MarkStudentLeftCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("MarkStudentLeft: starting for student {StudentId}", model.StudentId);

        if (model.StudentId is null)
            return Result.Failure<StudentDto>(StudentErrors.NotFound);

        if (!Enum.TryParse<LeaveReasonEnum>(model.Reason, ignoreCase: true, out var reason) || !Enum.IsDefined(reason))
        {
            _logger.LogInformation("MarkStudentLeft: rejected — reason invalid");
            return Result.Failure<StudentDto>(StudentErrors.LeaveReasonInvalid);
        }

        var student = await _students.GetByIdIncludingDeletedAsync(model.StudentId.Value, cancellationToken);
        if (student is null)
        {
            _logger.LogInformation("MarkStudentLeft: student {StudentId} not found", model.StudentId);
            return Result.Failure<StudentDto>(StudentErrors.NotFound);
        }

        if (student.LeftOn is not null)
        {
            _logger.LogInformation("MarkStudentLeft: student {StudentId} already left", student.Id);
            return Result.Failure<StudentDto>(StudentErrors.AlreadyLeft);
        }

        if (student.StatusId == (short)StudentStatusEnum.Frozen)
        {
            _logger.LogInformation("MarkStudentLeft: student {StudentId} is frozen", student.Id);
            return Result.Failure<StudentDto>(StudentErrors.LeaveWhileFrozen);
        }

        var today  = BusinessClock.Today(_time);
        var leftOn = model.LeftOn ?? today;
        if (leftOn > today || leftOn < student.JoinedOn)
        {
            _logger.LogInformation("MarkStudentLeft: rejected — leave date {LeftOn} out of range", leftOn);
            return Result.Failure<StudentDto>(StudentErrors.LeaveDateInvalid);
        }

        student.LeftOn          = leftOn;
        student.LeftReason      = reason;
        student.LeftNote        = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        student.ModifiedOn      = DateTimeOffset.UtcNow;
        student.ModifiedByEmail = model.ModifiedByEmail;
        student.ModifiedByName  = model.ModifiedByName;
        _students.Update(student);

        _activityLog.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.MarkedAsLeft, $"Student {student.FullName} was marked as left the center ({reason}).",
            model.ModifiedByEmail ?? string.Empty, model.ModifiedByName ?? string.Empty));

        _logger.LogInformation("MarkStudentLeft: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("MarkStudentLeft: succeeded — student {StudentId} marked as left ({Reason})", student.Id, reason);
        return Result.Success(student.ToDto());
    }
}

// ── Back to the center ──────────────────────────────────────────────────────────────────────────────
public sealed record ReturnStudentToCenterCommand(Guid StudentId, string? ActorEmail, string? ActorName) : ICommand<StudentDto>;

/// <summary>"Back to the center": clears the left marker. (Selling the student a subscription also brings them back.)</summary>
internal sealed class ReturnStudentToCenterCommandHandler : ICommandHandler<ReturnStudentToCenterCommand, StudentDto>
{
    private readonly IStudentRepository            _students;
    private readonly IStudentActivityLogRepository _activityLog;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly ILogger<ReturnStudentToCenterCommandHandler> _logger;

    public ReturnStudentToCenterCommandHandler(
        IStudentRepository students, IStudentActivityLogRepository activityLog, IUnitOfWork unitOfWork,
        ILogger<ReturnStudentToCenterCommandHandler> logger)
    {
        _students    = students;
        _activityLog = activityLog;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<StudentDto>> Handle(ReturnStudentToCenterCommand request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("ReturnStudentToCenter: starting for student {StudentId}", request.StudentId);

        var student = await _students.GetByIdIncludingDeletedAsync(request.StudentId, cancellationToken);
        if (student is null)
        {
            _logger.LogInformation("ReturnStudentToCenter: student {StudentId} not found", request.StudentId);
            return Result.Failure<StudentDto>(StudentErrors.NotFound);
        }

        if (student.LeftOn is null)
        {
            _logger.LogInformation("ReturnStudentToCenter: student {StudentId} has not left", student.Id);
            return Result.Failure<StudentDto>(StudentErrors.NotLeft);
        }

        student.LeftOn          = null;
        student.LeftReason      = null;
        student.LeftNote        = null;
        student.ModifiedOn      = DateTimeOffset.UtcNow;
        student.ModifiedByEmail = request.ActorEmail;
        student.ModifiedByName  = request.ActorName;
        _students.Update(student);

        _activityLog.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.ReturnedToCenter, $"Student {student.FullName} is back at the center.",
            request.ActorEmail ?? string.Empty, request.ActorName ?? string.Empty));

        _logger.LogInformation("ReturnStudentToCenter: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("ReturnStudentToCenter: succeeded — student {StudentId} is back", student.Id);
        return Result.Success(student.ToDto());
    }
}

// ── Rank correction ─────────────────────────────────────────────────────────────────────────────────
public sealed record CorrectStudentRankCommand(CorrectRankModel Model) : ICommand<StudentDto>;

/// <summary>
/// A rank correction, with a note (for example a student who joins with a belt). Adds a belt-history entry and an audit
/// log entry. Once Examinations exists, promotions come from exams. Owner, and the branch's manager.
/// </summary>
internal sealed class CorrectStudentRankCommandHandler : ICommandHandler<CorrectStudentRankCommand, StudentDto>
{
    private readonly IStudentRepository            _students;
    private readonly IStudentRankHistoryRepository _rankHistory;
    private readonly IStudentActivityLogRepository _activityLog;
    private readonly IAuditLogRepository           _auditLog;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly ILogger<CorrectStudentRankCommandHandler> _logger;

    public CorrectStudentRankCommandHandler(
        IStudentRepository students, IStudentRankHistoryRepository rankHistory, IStudentActivityLogRepository activityLog,
        IAuditLogRepository auditLog, IUnitOfWork unitOfWork, ILogger<CorrectStudentRankCommandHandler> logger)
    {
        _students    = students;
        _rankHistory = rankHistory;
        _activityLog = activityLog;
        _auditLog    = auditLog;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<StudentDto>> Handle(CorrectStudentRankCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("CorrectStudentRank: starting for student {StudentId}", model.StudentId);

        if (model.StudentId is null)
            return Result.Failure<StudentDto>(StudentErrors.NotFound);

        if (!Enum.TryParse<BeltLevelEnum>(model.Rank, ignoreCase: true, out var rank) || !Enum.IsDefined(rank))
        {
            _logger.LogInformation("CorrectStudentRank: rejected — rank invalid");
            return Result.Failure<StudentDto>(StudentErrors.RankInvalid);
        }

        if (string.IsNullOrWhiteSpace(model.Note))
        {
            _logger.LogInformation("CorrectStudentRank: rejected — note missing");
            return Result.Failure<StudentDto>(StudentErrors.NoteRequired);
        }

        var student = await _students.GetByIdIncludingDeletedAsync(model.StudentId.Value, cancellationToken);
        if (student is null)
        {
            _logger.LogInformation("CorrectStudentRank: student {StudentId} not found", model.StudentId);
            return Result.Failure<StudentDto>(StudentErrors.NotFound);
        }

        var before = student.BeltLevel;
        student.BeltLevel       = rank;
        student.ModifiedOn      = DateTimeOffset.UtcNow;
        student.ModifiedByEmail = model.ModifiedByEmail;
        student.ModifiedByName  = model.ModifiedByName;
        _students.Update(student);

        _rankHistory.Add(new StudentRankHistory
        {
            TenantId       = student.TenantId,
            BranchId       = student.BranchId,
            StudentId      = student.Id,
            Rank           = rank,
            Date           = DateOnly.FromDateTime(DateTime.UtcNow),
            Source         = RankSourceEnum.Correction,
            Note           = model.Note.Trim(),
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.ModifiedByEmail ?? string.Empty,
            CreatedByName  = model.ModifiedByName ?? string.Empty
        });

        _auditLog.Add(AuditLogMappings.NewEntry(
            student.TenantId, student.BranchId, "RankCorrected", nameof(Student), student.Id.ToString(),
            model.Note.Trim(), new { rank = before.ToString() }, new { rank = rank.ToString() },
            model.ModifiedByEmail, model.ModifiedByName));

        _activityLog.Add(StudentActivityLogMappings.NewLog(
            student.TenantId, student.BranchId, student.Id,
            StudentActivityType.RankCorrected, $"Student {student.FullName}'s rank was corrected from {before} to {rank}.",
            model.ModifiedByEmail ?? string.Empty, model.ModifiedByName ?? string.Empty));

        _logger.LogInformation("CorrectStudentRank: saving changes");
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("CorrectStudentRank: succeeded — student {StudentId} {Before} → {After}", student.Id, before, rank);
        return Result.Success(student.ToDto());
    }
}
