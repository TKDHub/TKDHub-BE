using Dojo.Application.Dtos.Invoices;
using Dojo.Application.Mappings.Billing;
using Dojo.Application.Mappings.Invoices;
using Dojo.Application.Models.Finance;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Finance;

/// <summary>The fixed void-reason lists of docs §10; a void always carries one of them and may carry a short note.</summary>
internal static class VoidReasons
{
    public static readonly string[] Payment = ["mistake", "wrongAmount", "refunded", "other"];
    public static readonly string[] Invoice = ["mistake", "wrongPlan", "changedMind", "other"];
    public static readonly string[] Expense = ["mistake", "wrongDetails", "moneyBack", "other"];

    public static string? Match(string[] allowed, string? value)
        => allowed.FirstOrDefault(r => string.Equals(r, value?.Trim(), StringComparison.OrdinalIgnoreCase));
}

// ── Void a receipt ──────────────────────────────────────────────────────────────────────────────────
public sealed record VoidPaymentCommand(VoidModel Model) : ICommand<PaymentDto>;

/// <summary>
/// Voids a receipt (owner only, docs §10 and roles §3): the payment is kept and marked void, the invoice owes the amount
/// again, and the students on it get the Balance due badge back. An audit entry records who, when and why.
/// </summary>
internal sealed class VoidPaymentCommandHandler : ICommandHandler<VoidPaymentCommand, PaymentDto>
{
    private readonly IPaymentRepository         _payments;
    private readonly IInvoiceRepository         _invoices;
    private readonly IStudentRepository         _students;
    private readonly IAuditLogRepository        _auditLog;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext               _userContext;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<VoidPaymentCommandHandler> _logger;

    public VoidPaymentCommandHandler(
        IPaymentRepository payments, IInvoiceRepository invoices, IStudentRepository students,
        IAuditLogRepository auditLog, IBillingSettingsRepository settings, IUserContext userContext,
        IUnitOfWork unitOfWork, ILogger<VoidPaymentCommandHandler> logger)
    {
        _payments    = payments;
        _invoices    = invoices;
        _students    = students;
        _auditLog    = auditLog;
        _settings    = settings;
        _userContext = userContext;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<PaymentDto>> Handle(VoidPaymentCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("VoidPayment: starting for payment {PaymentId}", model.Id);

        if (!_userContext.IsSuperAdmin)
            return Fail("only the owner may void", PaymentErrors.OwnerOnly);

        if (string.IsNullOrWhiteSpace(model.Reason))
            return Fail("reason missing", PaymentErrors.VoidReasonRequired);

        var reason = VoidReasons.Match(VoidReasons.Payment, model.Reason);
        if (reason is null)
            return Fail($"reason '{model.Reason}' not allowed", PaymentErrors.VoidReasonInvalid);

        var payment = model.Id is { } id ? await _payments.GetByIdAsync(id, cancellationToken) : null;
        if (payment is null)
            return Fail("payment not found", PaymentErrors.NotFound);

        if (payment.Status == RecordStatusEnum.Void)
            return Fail("payment already void", PaymentErrors.AlreadyVoid);

        var invoice = await _invoices.GetByIdAsync(payment.InvoiceId, cancellationToken);
        if (invoice is null)
            return Fail("invoice not found", PaymentErrors.InvoiceNotFound);

        var now = DateTimeOffset.UtcNow;
        payment.Status        = RecordStatusEnum.Void;
        payment.VoidedOn      = now;
        payment.VoidedByEmail = model.VoidedByEmail;
        payment.VoidedByName  = model.VoidedByName;
        payment.VoidReason    = reason;
        payment.VoidNote      = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();

        // The invoice's amounts always follow from its valid payments.
        var paid = invoice.Payments.Where(p => p.Status == RecordStatusEnum.Valid).Sum(p => p.Amount);
        invoice.ApplyPaid(paid);

        // Owing something again brings the Balance due badge back.
        if (invoice.Status == InvoiceStatusEnum.Issued && invoice.Balance > 0)
        {
            var studentIds = invoice.Lines.Where(l => l.StudentId.HasValue).Select(l => l.StudentId!.Value).Distinct().ToList();
            foreach (var student in await _students.GetByIdsAnyStatusAsync(studentIds, cancellationToken))
                student.HasBalanceDue = true;
        }

        _auditLog.Add(AuditLogMappings.NewEntry(
            payment.TenantId, payment.BranchId, "PaymentVoided", nameof(Payment), payment.Id.ToString(),
            payment.VoidNote is null ? reason : $"{reason}: {payment.VoidNote}",
            before: new { receipt = payment.ReceiptNumber, amount = payment.Amount, status = nameof(RecordStatusEnum.Valid) },
            after:  new { status = nameof(RecordStatusEnum.Void), invoice = invoice.Number, invoiceBalance = invoice.Balance },
            model.VoidedByEmail, model.VoidedByName));

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        _logger.LogInformation("VoidPayment: succeeded — {Receipt} voided, invoice {Invoice} balance {Balance}", payment.ReceiptNumber, invoice.Number, invoice.Balance);
        return Result.Success(payment.ToDto(currency, invoice.Number));
    }

    private Result<PaymentDto> Fail(string why, Error error)
    {
        _logger.LogInformation("VoidPayment: rejected — {Why}", why);
        return Result.Failure<PaymentDto>(error);
    }
}

// ── Void an invoice ─────────────────────────────────────────────────────────────────────────────────
public sealed record VoidInvoiceCommand(VoidModel Model) : ICommand<InvoiceDto>;

/// <summary>
/// Voids an invoice (owner only): only when nothing valid is paid, and only when each child's subscription on it is that
/// child's latest. Its subscriptions are cancelled and each student's summary goes back to the previous subscription
/// (or to none). The invoice number is never reused: the invoice stays, marked void.
/// </summary>
internal sealed class VoidInvoiceCommandHandler : ICommandHandler<VoidInvoiceCommand, InvoiceDto>
{
    private readonly IInvoiceRepository         _invoices;
    private readonly IEnrollmentRepository      _enrollments;
    private readonly IStudentRepository         _students;
    private readonly IAuditLogRepository        _auditLog;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext               _userContext;
    private readonly TimeProvider               _time;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<VoidInvoiceCommandHandler> _logger;

    public VoidInvoiceCommandHandler(
        IInvoiceRepository invoices, IEnrollmentRepository enrollments, IStudentRepository students,
        IAuditLogRepository auditLog, IBillingSettingsRepository settings, IUserContext userContext,
        TimeProvider time, IUnitOfWork unitOfWork, ILogger<VoidInvoiceCommandHandler> logger)
    {
        _invoices    = invoices;
        _enrollments = enrollments;
        _students    = students;
        _auditLog    = auditLog;
        _settings    = settings;
        _userContext = userContext;
        _time        = time;
        _unitOfWork  = unitOfWork;
        _logger      = logger;
    }

    public async Task<Result<InvoiceDto>> Handle(VoidInvoiceCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        _logger.LogInformation("VoidInvoice: starting for invoice {InvoiceId}", model.Id);

        if (!_userContext.IsSuperAdmin)
            return Fail("only the owner may void", InvoiceErrors.OwnerOnly);

        if (string.IsNullOrWhiteSpace(model.Reason))
            return Fail("reason missing", InvoiceErrors.VoidReasonRequired);

        var reason = VoidReasons.Match(VoidReasons.Invoice, model.Reason);
        if (reason is null)
            return Fail($"reason '{model.Reason}' not allowed", InvoiceErrors.VoidReasonInvalid);

        var invoice = model.Id is { } id ? await _invoices.GetByIdAsync(id, cancellationToken) : null;
        if (invoice is null)
            return Fail("invoice not found", InvoiceErrors.NotFound);

        if (invoice.Status == InvoiceStatusEnum.Void)
            return Fail("invoice already void", InvoiceErrors.AlreadyVoid);

        if (invoice.Payments.Any(p => p.Status == RecordStatusEnum.Valid))
            return Fail("invoice has valid receipts", InvoiceErrors.HasPayments);

        // Each child's subscription on this invoice must still be that child's latest one.
        var toCancel = invoice.Enrollments.Where(e => !e.IsCancelled).ToList();
        foreach (var enrollment in toCancel)
        {
            var latest = await _enrollments.GetLatestAsync(enrollment.StudentId, cancellationToken);
            if (latest is not null && latest.Id != enrollment.Id)
                return Fail($"student {enrollment.StudentId} has a later subscription", InvoiceErrors.NotLatestSubscription);
        }

        var now   = DateTimeOffset.UtcNow;
        var today = BusinessClock.Today(_time);

        var before = new { status = nameof(InvoiceStatusEnum.Issued), total = invoice.Total, balance = invoice.Balance };

        invoice.Status        = InvoiceStatusEnum.Void;
        invoice.PaymentStatus = InvoicePaymentStatusEnum.Void;
        invoice.VoidedOn      = now;
        invoice.VoidedByEmail = model.VoidedByEmail;
        invoice.VoidedByName  = model.VoidedByName;
        invoice.VoidReason    = reason;
        invoice.VoidNote      = string.IsNullOrWhiteSpace(model.Note) ? null : model.Note.Trim();
        invoice.Balance       = 0;

        var students = (await _students.GetByIdsAnyStatusAsync(toCancel.Select(e => e.StudentId).Distinct(), cancellationToken))
            .ToDictionary(s => s.Id);

        foreach (var enrollment in toCancel)
        {
            enrollment.IsCancelled      = true;
            enrollment.CancelledOn      = now;
            enrollment.CancelledByEmail = model.VoidedByEmail;
            enrollment.CancelledByName  = model.VoidedByName;

            if (!students.TryGetValue(enrollment.StudentId, out var student))
                continue;

            // The summary goes back to the subscription this one followed (if it is still standing), else to none.
            var previous = enrollment.PreviousEnrollmentId is { } prevId
                ? await _enrollments.GetByIdAsync(prevId, cancellationToken)
                : null;

            if (previous is { IsCancelled: false })
            {
                student.StartDate           = previous.StartDate;
                student.EndDate             = previous.EndDate;
                student.SubscriptionPlanId  = previous.PlanId;
                student.CurrentEnrollmentId = previous.Id;
                student.CurrentPlanName     = previous.PlanName;
                student.Price               = previous.PlanPrice;
                student.DurationMonths      = previous.PlanDurationMonths;
            }
            else
            {
                student.EndDate             = null;
                student.SubscriptionPlanId  = null;
                student.CurrentEnrollmentId = null;
                student.CurrentPlanName     = null;
            }

            student.ModifiedOn      = now;
            student.ModifiedByEmail = model.VoidedByEmail;
            student.ModifiedByName  = model.VoidedByName;
        }

        // Nothing is owed on this invoice any more: clear the badge of students with no other open invoice.
        foreach (var student in students.Values)
        {
            if (student.HasBalanceDue && !await _invoices.StudentHasOtherOpenInvoiceAsync(student.Id, [invoice.Id], cancellationToken))
                student.HasBalanceDue = false;
        }

        _auditLog.Add(AuditLogMappings.NewEntry(
            invoice.TenantId, invoice.BranchId, "InvoiceVoided", nameof(Invoice), invoice.Id.ToString(),
            invoice.VoidNote is null ? reason : $"{reason}: {invoice.VoidNote}",
            before,
            after: new { status = nameof(InvoiceStatusEnum.Void), number = invoice.Number, subscriptionsCancelled = toCancel.Count },
            model.VoidedByEmail, model.VoidedByName));

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        _logger.LogInformation("VoidInvoice: succeeded — {Number} voided, {Count} subscription(s) cancelled", invoice.Number, toCancel.Count);
        return Result.Success(invoice.ToDto(currency, today));
    }

    private Result<InvoiceDto> Fail(string why, Error error)
    {
        _logger.LogInformation("VoidInvoice: rejected — {Why}", why);
        return Result.Failure<InvoiceDto>(error);
    }
}
