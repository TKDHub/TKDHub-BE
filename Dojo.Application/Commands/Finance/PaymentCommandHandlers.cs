using Dojo.Application.Dtos.Invoices;
using Dojo.Application.Mappings.Invoices;
using Dojo.Application.Models.Finance;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Exceptions;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Finance;

/// <summary>The rules a recorded payment must meet (docs §10).</summary>
internal static class PaymentRules
{
    public const int MaxDaysBack = 30;
    public const int MaxInvoicesAtOnce = 6;

    /// <summary>The day received is at most 30 days back and never before the invoice date (or in the future).</summary>
    public static bool IsPaidOnValid(DateOnly paidOn, DateOnly invoiceIssued, DateOnly today)
        => paidOn <= today && paidOn >= today.AddDays(-MaxDaysBack) && paidOn >= invoiceIssued;
}

// ── Record a payment ────────────────────────────────────────────────────────────────────────────────
public sealed record RecordPaymentCommand(RecordPaymentModel Model) : ICommand<PaymentDto>;

/// <summary>
/// Records one payment against an invoice (docs §10, Payments). One transaction: the receipt number from the counter, the
/// payment, the invoice's amounts and status, and the Balance due badge of students who owe nothing else. If the
/// invoice's balance is not what the screen showed, nothing is saved ("changed meanwhile").
/// </summary>
internal sealed class RecordPaymentCommandHandler : ICommandHandler<RecordPaymentCommand, PaymentDto>
{
    private readonly IInvoiceRepository         _invoices;
    private readonly IStudentRepository         _students;
    private readonly IDocumentCounterRepository _counters;
    private readonly IBillingSettingsRepository _settings;
    private readonly TimeProvider               _time;
    private readonly IPaymentRepository _payments;
    private readonly ISavedRequestRepository _requests;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<RecordPaymentCommandHandler> _logger;

    public RecordPaymentCommandHandler(
        IInvoiceRepository invoices, IStudentRepository students, IDocumentCounterRepository counters,
        IBillingSettingsRepository settings, TimeProvider time, IUnitOfWork unitOfWork, ISavedRequestRepository requests, IPaymentRepository payments,
        ILogger<RecordPaymentCommandHandler> logger)
    {
        _invoices   = invoices;
        _students   = students;
        _counters   = counters;
        _settings   = settings;
        _time       = time;
        _payments = payments;
        _requests = requests;
        _unitOfWork = unitOfWork;
        _logger     = logger;
    }

    public async Task<Result<PaymentDto>> Handle(RecordPaymentCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var today = BusinessClock.Today(_time);
        _logger.LogInformation("RecordPayment: starting for invoice {InvoiceId}", model.InvoiceId);

        // Checked first: after the first save the balance is lower, so the checks below would refuse the repeat.
        if (model.RequestId is { } requestId && await _requests.FindAsync(requestId, cancellationToken) is { } saved)
            return await FirstResultAsync(saved, cancellationToken);

        if (model.InvoiceId is null)
            return Fail("invoice id missing", PaymentErrors.InvoiceNotFound);

        var amount = Math.Round(model.Amount, 3);
        if (amount <= 0)
            return Fail("amount not positive", PaymentErrors.AmountInvalid);

        var invoice = await _invoices.GetByIdAsync(model.InvoiceId.Value, cancellationToken);
        if (invoice is null)
            return Fail("invoice not found", PaymentErrors.InvoiceNotFound);

        if (invoice.Status == InvoiceStatusEnum.Void)
            return Fail("invoice is void", PaymentErrors.InvoiceVoid);

        if (amount > invoice.Balance)
            return Fail($"amount {amount} exceeds balance {invoice.Balance}", PaymentErrors.ExceedsBalance);

        var paidOn = model.PaidOn ?? today;
        if (!PaymentRules.IsPaidOnValid(paidOn, invoice.IssueDate, today))
            return Fail("day received out of range", PaymentErrors.DateInvalid);

        // The receipt number takes the year of the day received.
        var counter = await _counters.GetOrCreateAsync(DocumentCounter.BillingKey(invoice.Series, paidOn.Year), cancellationToken);
        var seq = counter.ReceiptNext;
        counter.ReceiptNext = seq + 1;

        var payment = new Payment
        {
            TenantId       = invoice.TenantId,
            BranchId       = invoice.BranchId,
            FamilyId       = invoice.FamilyId,
            Invoice        = invoice,
            ReceiptNumber  = InvoiceMappings.FormatReceiptNumber(invoice.Series, paidOn.Year, seq),
            Series         = invoice.Series,
            Year           = paidOn.Year,
            Seq            = seq,
            Amount         = amount,
            Method         = model.Method,
            Reference      = Clean(model.Reference),
            Note           = Clean(model.Note),
            PaidOn         = paidOn,
            Status         = RecordStatusEnum.Valid,
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.CreatedByEmail,
            CreatedByName  = model.CreatedByName
        };

        invoice.Payments.Add(payment);
        invoice.ApplyPaid(invoice.AmountPaid + amount);
        invoice.LastReceiptNumber = payment.ReceiptNumber;
        invoice.ModifiedOn        = DateTimeOffset.UtcNow;
        invoice.ModifiedByEmail   = model.CreatedByEmail;
        invoice.ModifiedByName    = model.CreatedByName;

        if (model.RequestId is { } newRequestId)
            _requests.Add(SavedRequest.For(newRequestId, invoice.TenantId, SavedRequest.Payment, payment.ReceiptNumber));

        // The due date moves only while something is left, and never before the issue date.
        if (invoice.Balance > 0 && model.DueDate is { } due)
            invoice.DueDate = due < invoice.IssueDate ? invoice.IssueDate : due;

        if (invoice.Balance == 0)
            await ClearBalanceBadgesAsync(new[] { invoice }, cancellationToken);

        _logger.LogInformation("RecordPayment: saving receipt {Receipt} ({Amount}) on {Invoice}", payment.ReceiptNumber, amount, invoice.Number);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            _logger.LogWarning("RecordPayment: receipt number {Receipt} was taken by another request", payment.ReceiptNumber);
            return Result.Failure<PaymentDto>(PaymentErrors.CounterBusy);
        }

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        _logger.LogInformation("RecordPayment: succeeded — {Receipt}, invoice {Invoice} is now {Status}", payment.ReceiptNumber, invoice.Number, invoice.PaymentStatus);
        return Result.Success(payment.ToDto(currency, invoice.Number));
    }

    /// <summary>
    /// Clears the Balance due badge of each student on the given (now fully paid) invoices who owes nothing else. The
    /// badge is a hint for lists; the invoices stay the truth.
    /// </summary>
    private async Task<Result<PaymentDto>> FirstResultAsync(SavedRequest saved, CancellationToken cancellationToken)
    {
        if (saved.Operation != SavedRequest.Payment
            || await _payments.GetByReceiptNumberAsync(saved.Result, cancellationToken) is not { } payment)
            return Fail("request id already used", RequestErrors.AlreadyUsed);

        _logger.LogInformation("RecordPayment: request already saved as {Receipt}", payment.ReceiptNumber);
        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        return Result.Success(payment.ToDto(currency));
    }

    private async Task ClearBalanceBadgesAsync(IReadOnlyCollection<Invoice> paid, CancellationToken cancellationToken)
    {
        var paidIds    = paid.Select(i => i.Id).ToList();
        var studentIds = paid.SelectMany(i => i.Lines).Where(l => l.StudentId.HasValue).Select(l => l.StudentId!.Value).Distinct().ToList();
        if (studentIds.Count == 0)
            return;

        foreach (var student in await _students.GetByIdsAnyStatusAsync(studentIds, cancellationToken))
        {
            if (!student.HasBalanceDue)
                continue;

            if (!await _invoices.StudentHasOtherOpenInvoiceAsync(student.Id, paidIds, cancellationToken))
                student.HasBalanceDue = false;
        }
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Result<PaymentDto> Fail(string why, Error error)
    {
        _logger.LogInformation("RecordPayment: rejected — {Why}", why);
        return Result.Failure<PaymentDto>(error);
    }
}

// ── Pay family balance ──────────────────────────────────────────────────────────────────────────────
public sealed record PayFamilyBalanceCommand(PayFamilyBalanceModel Model) : ICommand<List<PaymentDto>>;

/// <summary>
/// "Pay family balance": splits one amount across the family's open invoices, oldest due date first, one receipt per
/// invoice, up to 6 invoices at a time. One transaction, so either every receipt is saved or none is.
/// </summary>
internal sealed class PayFamilyBalanceCommandHandler : ICommandHandler<PayFamilyBalanceCommand, List<PaymentDto>>
{
    private readonly IInvoiceRepository         _invoices;
    private readonly IStudentRepository         _students;
    private readonly IDocumentCounterRepository _counters;
    private readonly IBillingSettingsRepository _settings;
    private readonly TimeProvider               _time;
    private readonly IPaymentRepository _payments;
    private readonly ISavedRequestRepository _requests;
    private readonly IUnitOfWork                _unitOfWork;
    private readonly ILogger<PayFamilyBalanceCommandHandler> _logger;

    public PayFamilyBalanceCommandHandler(
        IInvoiceRepository invoices, IStudentRepository students, IDocumentCounterRepository counters,
        IBillingSettingsRepository settings, TimeProvider time, IUnitOfWork unitOfWork, ISavedRequestRepository requests, IPaymentRepository payments,
        ILogger<PayFamilyBalanceCommandHandler> logger)
    {
        _invoices   = invoices;
        _students   = students;
        _counters   = counters;
        _settings   = settings;
        _time       = time;
        _payments = payments;
        _requests = requests;
        _unitOfWork = unitOfWork;
        _logger     = logger;
    }

    public async Task<Result<List<PaymentDto>>> Handle(PayFamilyBalanceCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var today = BusinessClock.Today(_time);
        _logger.LogInformation("PayFamilyBalance: starting for family {FamilyId}", model.FamilyId);

        if (model.RequestId is { } requestId && await _requests.FindAsync(requestId, cancellationToken) is { } saved)
            return await FirstResultAsync(saved, cancellationToken);

        var amount = Math.Round(model.Amount, 3);
        if (amount <= 0)
            return Fail("amount not positive", PaymentErrors.AmountInvalid);

        // Oldest due date first, at most 6 at a time.
        var open = (await _invoices.GetOpenByFamilyAsync(model.FamilyId, cancellationToken))
            .Take(PaymentRules.MaxInvoicesAtOnce)
            .ToList();

        if (open.Count == 0)
            return Fail("no open invoices", PaymentErrors.NothingToPay);

        if (amount > open.Sum(i => i.Balance))
            return Fail("amount exceeds the open balance", PaymentErrors.ExceedsBalance);

        var paidOn = model.PaidOn ?? today;
        if (open.Any(i => !PaymentRules.IsPaidOnValid(paidOn, i.IssueDate, today)))
            return Fail("day received out of range", PaymentErrors.DateInvalid);

        var payments  = new List<(Payment Payment, Invoice Invoice)>();
        var remaining = amount;

        foreach (var invoice in open)
        {
            if (remaining <= 0)
                break;

            var share = Math.Min(remaining, invoice.Balance);

            var counter = await _counters.GetOrCreateAsync(DocumentCounter.BillingKey(invoice.Series, paidOn.Year), cancellationToken);
            var seq = counter.ReceiptNext;
            counter.ReceiptNext = seq + 1;

            var payment = new Payment
            {
                TenantId       = invoice.TenantId,
                BranchId       = invoice.BranchId,
                FamilyId       = invoice.FamilyId,
                Invoice        = invoice,
                ReceiptNumber  = InvoiceMappings.FormatReceiptNumber(invoice.Series, paidOn.Year, seq),
                Series         = invoice.Series,
                Year           = paidOn.Year,
                Seq            = seq,
                Amount         = share,
                Method         = model.Method,
                Reference      = Clean(model.Reference),
                Note           = Clean(model.Note),
                PaidOn         = paidOn,
                Status         = RecordStatusEnum.Valid,
                StatusId       = (short)EntityStatusEnum.Active,
                CreatedOn      = DateTimeOffset.UtcNow,
                CreatedByEmail = model.CreatedByEmail,
                CreatedByName  = model.CreatedByName
            };

            invoice.Payments.Add(payment);
            invoice.ApplyPaid(invoice.AmountPaid + share);
            invoice.LastReceiptNumber = payment.ReceiptNumber;
            invoice.ModifiedOn        = DateTimeOffset.UtcNow;
            invoice.ModifiedByEmail   = model.CreatedByEmail;
            invoice.ModifiedByName    = model.CreatedByName;

            payments.Add((payment, invoice));
            remaining -= share;
        }

        // Clear the Balance due badge of students whose every open invoice was just paid in full.
        if (model.RequestId is { } newRequestId)
            _requests.Add(SavedRequest.For(newRequestId, payments[0].Invoice.TenantId, SavedRequest.FamilyPayment,
                payments.Select(p => p.Payment.ReceiptNumber).ToArray()));

        var fullyPaid  = payments.Where(p => p.Invoice.Balance == 0).Select(p => p.Invoice).ToList();
        var paidIds    = fullyPaid.Select(i => i.Id).ToList();
        var studentIds = fullyPaid.SelectMany(i => i.Lines).Where(l => l.StudentId.HasValue).Select(l => l.StudentId!.Value).Distinct().ToList();

        if (studentIds.Count > 0)
        {
            foreach (var student in await _students.GetByIdsAnyStatusAsync(studentIds, cancellationToken))
            {
                if (student.HasBalanceDue && !await _invoices.StudentHasOtherOpenInvoiceAsync(student.Id, paidIds, cancellationToken))
                    student.HasBalanceDue = false;
            }
        }

        _logger.LogInformation("PayFamilyBalance: saving {Count} receipt(s) totalling {Amount}", payments.Count, amount);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            _logger.LogWarning("PayFamilyBalance: a receipt number was taken by another request");
            return Result.Failure<List<PaymentDto>>(PaymentErrors.CounterBusy);
        }

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        _logger.LogInformation("PayFamilyBalance: succeeded — {Count} receipt(s)", payments.Count);
        return Result.Success(payments.Select(p => p.Payment.ToDto(currency, p.Invoice.Number)).ToList());
    }

    private async Task<Result<List<PaymentDto>>> FirstResultAsync(SavedRequest saved, CancellationToken cancellationToken)
    {
        if (saved.Operation != SavedRequest.FamilyPayment)
            return Fail("request id already used", RequestErrors.AlreadyUsed);

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        var receipts = new List<PaymentDto>();
        foreach (var number in saved.Result.Split(','))
        {
            if (await _payments.GetByReceiptNumberAsync(number, cancellationToken) is not { } payment)
                return Fail("request id already used in another branch", RequestErrors.AlreadyUsed);
            receipts.Add(payment.ToDto(currency));
        }

        _logger.LogInformation("PayFamilyBalance: request already saved — {Count} receipt(s)", receipts.Count);
        return Result.Success(receipts);
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Result<List<PaymentDto>> Fail(string why, Error error)
    {
        _logger.LogInformation("PayFamilyBalance: rejected — {Why}", why);
        return Result.Failure<List<PaymentDto>>(error);
    }
}
