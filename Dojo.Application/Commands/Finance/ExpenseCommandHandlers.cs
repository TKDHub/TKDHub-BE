using Shared.Domain.Exceptions;
using Dojo.Application.Dtos.Finance;
using Dojo.Application.Mappings.Billing;
using Dojo.Application.Mappings.Finance;
using Dojo.Application.Models.Finance;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Finance;

// ── Add an expense ──────────────────────────────────────────────────────────────────────────────────
public sealed record CreateExpenseCommand(ExpenseModel Model, Guid BranchId, Guid TenantId) : ICommand<ExpenseDto>;

/// <summary>
/// Adds an expense (docs §10): an amount of more than 0 up to 99,999.999, a date from today back to 90 days, the Other
/// category needs a note. Salaries are for the owner only and are hidden from every manager's list.
/// </summary>
internal sealed class CreateExpenseCommandHandler : ICommandHandler<CreateExpenseCommand, ExpenseDto>
{
    public const decimal MaxAmount = 99_999.999m;
    public const int MaxDaysBack = 90;

    private readonly IExpenseRepository         _expenses;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext               _userContext;
    private readonly TimeProvider               _time;
    private readonly ISavedRequestRepository _requests;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<CreateExpenseCommandHandler> _logger;

    public CreateExpenseCommandHandler(
        IExpenseRepository expenses, IBillingSettingsRepository settings, IUserContext userContext,
        TimeProvider time, IUnitOfWork unitOfWork, ISavedRequestRepository requests, ILogger<CreateExpenseCommandHandler> logger)
    {
        _expenses    = expenses;
        _settings    = settings;
        _userContext = userContext;
        _time        = time;
        _requests = requests;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<ExpenseDto>> Handle(CreateExpenseCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var today = BusinessClock.Today(_time);
        _logger.LogInformation("CreateExpense: starting — {Category}, amount {Amount}", model.Category, model.Amount);

        if (model.RequestId is { } requestId && await _requests.FindAsync(requestId, cancellationToken) is { } saved)
        {
            if (saved.Operation != SavedRequest.Expense
                || await _expenses.GetByIdAsync(Guid.Parse(saved.Result), cancellationToken) is not { } first
                || (first.OwnerOnly && !_userContext.IsSuperAdmin))
                return Fail("request id already used", RequestErrors.AlreadyUsed);

            _logger.LogInformation("CreateExpense: request already saved as {ExpenseId}", first.Id);
            return Result.Success(first.ToDto((await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD"));
        }

        if (request.BranchId == Guid.Empty)
            return Fail("branch id empty", ExpenseErrors.BranchRequired);

        if (!Enum.IsDefined(model.Category))
            return Fail("category invalid", ExpenseErrors.CategoryInvalid);

        if (!Enum.IsDefined(model.Method))
            return Fail("method invalid", ExpenseErrors.MethodInvalid);

        var amount = Math.Round(model.Amount, 3);
        if (amount <= 0 || amount > MaxAmount)
            return Fail("amount out of range", ExpenseErrors.AmountInvalid);

        var date = model.Date ?? today;
        if (date > today || date < today.AddDays(-MaxDaysBack))
            return Fail("date out of range", ExpenseErrors.DateInvalid);

        if (model.Category == ExpenseCategoryEnum.Other && string.IsNullOrWhiteSpace(model.Note))
            return Fail("note missing for Other", ExpenseErrors.NoteRequired);

        // Salaries are the owner's: a manager can neither add nor see them.
        var ownerOnly = model.Category == ExpenseCategoryEnum.Salaries;
        if (ownerOnly && !_userContext.IsSuperAdmin)
            return Fail("a manager cannot add salaries", ExpenseErrors.OwnerOnly);

        var expense = new Expense
        {
            Id             = Guid.CreateVersion7(),
            TenantId       = request.TenantId,
            BranchId       = request.BranchId,
            Date           = date,
            Category       = model.Category,
            OwnerOnly      = ownerOnly,
            Amount         = amount,
            Method         = model.Method,
            PaidTo         = Clean(model.PaidTo),
            Note           = Clean(model.Note),
            PhotoUrl       = Clean(model.PhotoUrl),
            Status         = RecordStatusEnum.Valid,
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.CreatedByEmail,
            CreatedByName  = model.CreatedByName
        };

        _expenses.Add(expense);

        if (model.RequestId is { } newRequestId)
            _requests.Add(SavedRequest.For(newRequestId, request.TenantId, SavedRequest.Expense, expense.Id.ToString()));

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException) when (model.RequestId is not null)
        {
            return Fail("same request is being saved", RequestErrors.Busy);
        }

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        _logger.LogInformation("CreateExpense: succeeded — {ExpenseId}", expense.Id);
        return Result.Success(expense.ToDto(currency));
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Result<ExpenseDto> Fail(string why, Error error)
    {
        _logger.LogInformation("CreateExpense: rejected — {Why}", why);
        return Result.Failure<ExpenseDto>(error);
    }
}

// ── Void an expense ─────────────────────────────────────────────────────────────────────────────────
public sealed record VoidExpenseCommand(VoidModel Model) : ICommand<ExpenseDto>;

/// <summary>
/// Voids an expense: the owner can void any, a manager only the ones they entered. A reason from the fixed list is
/// required, and an audit entry records it. The expense stays, marked void, and stops counting.
/// </summary>
internal sealed class VoidExpenseCommandHandler : ICommandHandler<VoidExpenseCommand, ExpenseDto>
{
    private readonly IExpenseRepository         _expenses;
    private readonly IAuditLogRepository        _auditLog;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext               _userContext;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<VoidExpenseCommandHandler> _logger;

    public VoidExpenseCommandHandler(
        IExpenseRepository expenses, IAuditLogRepository auditLog, IBillingSettingsRepository settings,
        IUserContext userContext, IUnitOfWork unitOfWork, ILogger<VoidExpenseCommandHandler> logger)
    {
        _expenses    = expenses;
        _auditLog    = auditLog;
        _settings    = settings;
        _userContext = userContext;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<ExpenseDto>> Handle(VoidExpenseCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("VoidExpense: starting for expense {ExpenseId}", model.Id);

        if (string.IsNullOrWhiteSpace(model.Reason))
            return Fail("reason missing", ExpenseErrors.VoidReasonRequired);

        var reason = VoidReasons.Match(VoidReasons.Expense, model.Reason);
        if (reason is null)
            return Fail($"reason '{model.Reason}' not allowed", ExpenseErrors.VoidReasonInvalid);

        var expense = model.Id is { } id ? await _expenses.GetByIdAsync(id, cancellationToken) : null;

        // A manager must not learn that a salary exists, so it answers "not found" like any unknown id.
        if (expense is null || (expense.OwnerOnly && !_userContext.IsSuperAdmin))
            return Fail("expense not found", ExpenseErrors.NotFound);

        if (expense.Status == RecordStatusEnum.Void)
            return Fail("expense already void", ExpenseErrors.AlreadyVoid);

        if (!_userContext.IsSuperAdmin
            && !string.Equals(expense.CreatedByEmail, model.VoidedByEmail, StringComparison.OrdinalIgnoreCase))
            return Fail("a manager may only void their own expenses", ExpenseErrors.CannotVoidOthers);

        expense.Status        = RecordStatusEnum.Void;
        expense.VoidedOn      = DateTimeOffset.UtcNow;
        expense.VoidedByEmail = model.VoidedByEmail;
        expense.VoidedByName  = model.VoidedByName;
        expense.VoidReason    = reason;
        expense.VoidNote      = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();

        _auditLog.Add(AuditLogMappings.NewEntry(
            expense.TenantId, expense.BranchId, "ExpenseVoided", nameof(Expense), expense.Id.ToString(),
            expense.VoidNote is null ? reason : $"{reason}: {expense.VoidNote}",
            before: new { category = expense.Category.ToString(), amount = expense.Amount, date = expense.Date },
            after:  new { status = nameof(RecordStatusEnum.Void) },
            model.VoidedByEmail, model.VoidedByName));

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        _logger.LogInformation("VoidExpense: succeeded — {ExpenseId} voided", expense.Id);
        return Result.Success(expense.ToDto(currency));
    }

    private Result<ExpenseDto> Fail(string why, Error error)
    {
        _logger.LogInformation("VoidExpense: rejected — {Why}", why);
        return Result.Failure<ExpenseDto>(error);
    }
}
