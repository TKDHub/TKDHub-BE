using Dojo.Application.Dtos.Checkout;
using Dojo.Application.Mappings.Billing;
using Dojo.Application.Mappings.Invoices;
using Dojo.Application.Mappings.Students;
using Dojo.Application.Models.Checkout;
using Dojo.Application.Services.Checkout;
using Dojo.Domain.Constants;
using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Dojo.Domain.Services.Checkout;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Enums;
using Shared.Domain.Exceptions;
using Shared.Domain.Primitives;

namespace Dojo.Application.Commands.Checkout;

public sealed record ConfirmCheckoutCommand(CheckoutModel Model, Guid BranchId, Guid TenantId) : ICommand<CheckoutResultDto>;

/// <summary>
/// Confirm (docs/students-and-billing.md §10): one transaction saves the subscriptions, the numbered invoice, the payment
/// if any, the counter, each student's summary fields and a plan's first sale. Nothing half-saves. The server prices the
/// checkout again with the same calculator the live quote used, so a price changed meanwhile never slips through.
/// </summary>
internal sealed class ConfirmCheckoutCommandHandler : ICommandHandler<ConfirmCheckoutCommand, CheckoutResultDto>
{
    private readonly CheckoutPlanner               _planner;
    private readonly IInvoiceRepository            _invoices;
    private readonly IDocumentCounterRepository    _counters;
    private readonly IStudentActivityLogRepository _activityLog;
    private readonly IAuditLogRepository           _auditLog;
    private readonly IBranchService                _branchService;
    private readonly IUserContext                  _userContext;
    private readonly TimeProvider                  _time;
    private readonly IUnitOfWork                   _unitOfWork;
    private readonly ILogger<ConfirmCheckoutCommandHandler> _logger;

    public ConfirmCheckoutCommandHandler(
        CheckoutPlanner planner,
        IInvoiceRepository invoices,
        IDocumentCounterRepository counters,
        IStudentActivityLogRepository activityLog,
        IAuditLogRepository auditLog,
        IBranchService branchService,
        IUserContext userContext,
        TimeProvider time,
        IUnitOfWork unitOfWork,
        ILogger<ConfirmCheckoutCommandHandler> logger)
    {
        _planner       = planner;
        _invoices      = invoices;
        _counters      = counters;
        _activityLog   = activityLog;
        _auditLog      = auditLog;
        _branchService = branchService;
        _userContext   = userContext;
        _time          = time;
        _unitOfWork    = unitOfWork;
        _logger        = logger;
    }

    public async Task<Result<CheckoutResultDto>> Handle(ConfirmCheckoutCommand request, CancellationToken cancellationToken)
    {
        var model = request.Model;
        var today = BusinessClock.Today(_time);
        _logger.LogInformation("ConfirmCheckout: starting for family {FamilyId}, {Lines} line(s)", model.FamilyId, model.Lines.Count);

        if (request.BranchId == Guid.Empty)
            return Fail("branch id empty", CheckoutErrors.BranchRequired);

        var branch = await _branchService.GetBranchAsync(request.BranchId, cancellationToken);
        if (branch is null || branch.TenantId != request.TenantId)
            return Fail("branch not found for the tenant", CheckoutErrors.BranchRequired);

        // ── Saved already? A Confirm pressed again after a dropped connection must not save twice ──
        if (model.CheckoutId is { } checkoutId)
        {
            var existing = await _invoices.GetByIdAsync(checkoutId, cancellationToken);
            if (existing is not null)
            {
                if (existing.FamilyId != model.FamilyId)
                    return Fail("checkout id already used by another family", CheckoutErrors.AlreadySaved);

                _logger.LogInformation("ConfirmCheckout: checkout {CheckoutId} was already saved as {Number}", checkoutId, existing.Number);
                var currency = branch.Currency ?? "JOD";
                var saved = existing.Payments.OrderBy(p => p.CreatedOn).FirstOrDefault();

                return Result.Success(new CheckoutResultDto
                {
                    Invoice       = existing.ToDto(currency, today),
                    ReceiptNumber = saved?.ReceiptNumber,
                    AlreadySaved  = true
                });
            }
        }

        // ── Price it again, on the server ───────────────────────────────────────────────────────────
        var context = new CheckoutContext(request.BranchId, request.TenantId, _userContext.IsSuperAdmin, today, model.CreatedByEmail, model.CreatedByName);
        var planned = await _planner.PlanAsync(model, context, persistDefaultSettings: true, cancellationToken);
        if (planned.IsFailure)
            return Fail(planned.Error.Code, planned.Error);

        var plan  = planned.Value;
        var quote = plan.Quote;

        if (!quote.IsValid)
        {
            var issues = string.Join("; ", quote.Lines.SelectMany(l => l.Issues.Select(i => $"{l.Line.StudentId}: {i}")));
            _logger.LogInformation("ConfirmCheckout: rejected — a line is not valid ({Issues})", issues);
            return Result.Failure<CheckoutResultDto>(new Error(CheckoutErrors.LineInvalid.Code, $"{CheckoutErrors.LineInvalid.Description} ({issues})"));
        }

        if (model.ExpectedTotal is { } expected && expected != quote.Total)
            return Fail($"price changed — screen {expected}, server {quote.Total}", CheckoutErrors.PlanChanged);

        // ── The payment ─────────────────────────────────────────────────────────────────────────────
        var total   = quote.Total;
        var paidNow = Math.Round(model.Payment?.Amount ?? 0m, 3);

        if (paidNow < 0 || paidNow > total)
            return Fail("payment amount out of range", CheckoutErrors.PaymentInvalid);

        if (paidNow > 0 && model.Payment?.Method is null)
            return Fail("payment method missing", CheckoutErrors.PaymentMethodRequired);

        var issueDate = today;
        var dueDate   = paidNow >= total
            ? today
            : model.Payment?.DueDate ?? today.AddDays(plan.Rules.InvoiceDueDays);

        if (dueDate < issueDate)
            dueDate = issueDate;

        // ── Numbers, taken inside this transaction: only a saved checkout uses one, so a series has no gaps ──
        var series  = plan.Settings.SeriesFor(request.BranchId);
        var counter = await _counters.GetOrCreateAsync(DocumentCounter.BillingKey(series, today.Year), cancellationToken);

        var invoiceSeq = counter.InvoiceNext;
        counter.InvoiceNext = invoiceSeq + 1;

        var invoice = new Invoice
        {
            Id                 = model.CheckoutId ?? Guid.CreateVersion7(),
            TenantId           = request.TenantId,
            BranchId           = request.BranchId,
            FamilyId           = plan.Family.Id,
            Number             = InvoiceMappings.FormatInvoiceNumber(series, today.Year, invoiceSeq),
            Series             = series,
            Year               = today.Year,
            Seq                = invoiceSeq,
            BillToFamilyName   = plan.Family.Name,
            BillToGuardianName = plan.Family.Guardians.FirstOrDefault(g => g.IsPrimary)?.Name,
            BillToPhone        = plan.Family.Guardians.FirstOrDefault(g => g.IsPrimary)?.Phone,
            IssueDate          = issueDate,
            DueDate            = dueDate,
            Kind               = InvoiceKindEnum.Checkout,
            Total              = total,
            Status             = InvoiceStatusEnum.Issued,
            StatusId           = (short)EntityStatusEnum.Active,
            CreatedOn          = DateTimeOffset.UtcNow,
            CreatedByEmail     = model.CreatedByEmail,
            CreatedByName      = model.CreatedByName
        };

        var now      = DateTimeOffset.UtcNow;
        var sort     = 0;
        var currencyCode = plan.Settings.Currency;

        foreach (var pl in plan.Lines)
        {
            var q       = pl.Quote;
            var student = pl.Student;
            var enrollmentId = Guid.CreateVersion7();

            var enrollment = new Enrollment
            {
                Id                   = enrollmentId,
                TenantId             = request.TenantId,
                BranchId             = request.BranchId,
                StudentId            = student.Id,
                FamilyId             = plan.Family.Id,
                Invoice              = invoice,
                PlanId               = pl.Plan.Id,
                PlanName             = pl.Plan.Name,
                PlanDurationMonths   = pl.Plan.DurationMonths,
                PlanSessionsPerWeek  = pl.Plan.SessionsPerWeek,
                StartDate            = q.Line.StartDate,
                EndDate              = q.EndDate,
                Kind                 = q.Kind,
                PreviousEnrollmentId = pl.Previous?.Id,
                PlanPrice            = q.PlanPrice,
                PlanFee              = q.PlanFee,
                BusMonthlyAmount     = q.BusAmount > 0 ? q.Line.BusMonthlyFee : null,
                BusMonths            = q.BusMonths,
                BusAmount            = q.BusAmount,
                BusPickupArea        = q.BusAmount > 0 ? q.Line.BusPickupArea?.Trim() : null,
                RegistrationFee      = q.RegistrationFee,
                Total                = q.Total,
                StatusId             = (short)EntityStatusEnum.Active,
                CreatedOn            = now,
                CreatedByEmail       = model.CreatedByEmail,
                CreatedByName        = model.CreatedByName
            };

            if (q.Line.Discount is { } discount && q.DiscountAmount > 0)
            {
                enrollment.DiscountReasonId   = discount.ReasonId == Guid.Empty ? pl.Reason?.Id : discount.ReasonId;
                enrollment.DiscountReasonName = discount.ReasonName;
                enrollment.DiscountType       = discount.Type;
                enrollment.DiscountValue      = discount.Value;
                enrollment.DiscountAmount     = q.DiscountAmount;
                enrollment.DiscountNote       = string.IsNullOrWhiteSpace(discount.Note) ? null : discount.Note.Trim();
                enrollment.DiscountByEmail    = model.CreatedByEmail;

                AuditIfOverridden(request, plan, pl, discount, enrollmentId, model);
            }

            invoice.Enrollments.Add(enrollment);

            // The lines are the readable breakdown, and add up to the total: plan, discount (negative), bus, registration fee.
            var who = student.FullName;
            invoice.Lines.Add(Line(invoice, request, InvoiceLineTypeEnum.Plan, $"{who}: {pl.Plan.Name}, {q.Line.StartDate:d MMM yyyy} – {q.EndDate:d MMM yyyy}", student.Id, enrollmentId, q.PlanPrice, ++sort, model));

            if (q.DiscountAmount > 0)
                invoice.Lines.Add(Line(invoice, request, InvoiceLineTypeEnum.Discount,
                    $"{who}: {q.Line.Discount!.ReasonName} {(q.Line.Discount.Type == DiscountTypeEnum.Percentage ? $"{q.Line.Discount.Value:0.###}%" : string.Empty)}".TrimEnd(),
                    student.Id, enrollmentId, -q.DiscountAmount, ++sort, model));

            if (q.BusAmount > 0)
                invoice.Lines.Add(Line(invoice, request, InvoiceLineTypeEnum.Bus,
                    $"{who}: Bus, {q.Line.BusMonthlyFee:0.000} × {q.BusMonths} month{(q.BusMonths == 1 ? string.Empty : "s")}",
                    student.Id, enrollmentId, q.BusAmount, ++sort, model));

            if (q.RegistrationFee > 0)
                invoice.Lines.Add(Line(invoice, request, InvoiceLineTypeEnum.RegistrationFee, $"{who}: Registration fee", student.Id, enrollmentId, q.RegistrationFee, ++sort, model));

            // ── The student's summary: what the lists and Attendance read. No amounts. ─────────────────
            student.StartDate           = q.Line.StartDate;
            student.EndDate             = q.EndDate;
            student.SubscriptionPlanId  = pl.Plan.Id;
            student.CurrentEnrollmentId = enrollmentId;
            student.CurrentPlanName     = pl.Plan.Name;
            student.Price               = pl.Plan.Price;
            student.DurationMonths      = pl.Plan.DurationMonths;
            student.Currency            = currencyCode;

            // Selling to a student who left, or whom the expiry sweep marked inactive, brings them back.
            student.LeftOn      = null;
            student.LeftReason  = null;
            student.LeftNote    = null;
            if (student.StatusId == (short)StudentStatusEnum.Inactive)
                student.StatusId = (short)StudentStatusEnum.Active;

            if (total - paidNow > 0)
                student.HasBalanceDue = true;

            student.ModifiedOn      = now;
            student.ModifiedByEmail = model.CreatedByEmail;
            student.ModifiedByName  = model.CreatedByName;

            // The plan's first sale locks its duration.
            pl.Plan.FirstSoldAt ??= now;

            _activityLog.Add(StudentActivityLogMappings.NewLog(
                request.TenantId, request.BranchId, student.Id,
                StudentActivityType.SubscriptionSold,
                $"{who} was sold {pl.Plan.Name} ({q.Kind}) from {q.Line.StartDate:yyyy-MM-dd} to {q.EndDate:yyyy-MM-dd} on {invoice.Number}.",
                model.CreatedByEmail, model.CreatedByName));
        }

        // ── Pay now ─────────────────────────────────────────────────────────────────────────────────
        string? receiptNumber = null;
        if (paidNow > 0)
        {
            var receiptSeq = counter.ReceiptNext;
            counter.ReceiptNext = receiptSeq + 1;
            receiptNumber = InvoiceMappings.FormatReceiptNumber(series, today.Year, receiptSeq);

            invoice.Payments.Add(new Payment
            {
                TenantId       = request.TenantId,
                BranchId       = request.BranchId,
                FamilyId       = plan.Family.Id,
                Invoice        = invoice,
                ReceiptNumber  = receiptNumber,
                Series         = series,
                Year           = today.Year,
                Seq            = receiptSeq,
                Amount         = paidNow,
                Method         = model.Payment!.Method!.Value,
                Reference      = Clean(model.Payment.Reference),
                Note           = Clean(model.Payment.Note),
                PaidOn         = today,
                Status         = RecordStatusEnum.Valid,
                StatusId       = (short)EntityStatusEnum.Active,
                CreatedOn      = now,
                CreatedByEmail = model.CreatedByEmail,
                CreatedByName  = model.CreatedByName
            });

            invoice.LastReceiptNumber = receiptNumber;
        }

        // Paid / partially paid / not paid follows from the amounts (a zero-total invoice is paid at once).
        invoice.ApplyPaid(paidNow);

        _invoices.Add(invoice);

        _logger.LogInformation("ConfirmCheckout: saving {Number} (total {Total}, paid {Paid})", invoice.Number, total, paidNow);

        try
        {
            await _unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch (ConcurrencyConflictException)
        {
            // Another sale took the same number at the same moment (or this checkout was just saved by a retry).
            _logger.LogWarning("ConfirmCheckout: number {Number} was taken by another request", invoice.Number);
            return Result.Failure<CheckoutResultDto>(CheckoutErrors.CounterBusy);
        }

        _logger.LogInformation("ConfirmCheckout: succeeded — invoice {Number} saved for family {FamilyId}", invoice.Number, plan.Family.Id);

        return Result.Success(new CheckoutResultDto
        {
            Invoice       = invoice.ToDto(currencyCode, today),
            ReceiptNumber = receiptNumber,
            AlreadySaved  = false
        });
    }

    private static InvoiceLine Line(
        Invoice invoice, ConfirmCheckoutCommand request, InvoiceLineTypeEnum type, string description,
        Guid studentId, Guid enrollmentId, decimal amount, int sort, CheckoutModel model)
        => new()
        {
            TenantId       = request.TenantId,
            BranchId       = request.BranchId,
            Invoice        = invoice,
            Type           = type,
            Description    = description,
            StudentId      = studentId,
            EnrollmentId   = enrollmentId,
            Amount         = amount,
            SortOrder      = sort,
            StatusId       = (short)EntityStatusEnum.Active,
            CreatedOn      = DateTimeOffset.UtcNow,
            CreatedByEmail = model.CreatedByEmail,
            CreatedByName  = model.CreatedByName
        };

    /// <summary>
    /// "Discounts above the reason's default" are one of the actions the audit log records. The family discount filled
    /// in automatically at its default is not an override; anything else that differs from the reason's default is.
    /// </summary>
    private void AuditIfOverridden(
        ConfirmCheckoutCommand request, CheckoutPlan plan, PlannedLine pl, DiscountInput discount, Guid enrollmentId, CheckoutModel model)
    {
        var reason = pl.Reason;
        if (reason is null)
            return;

        var overridden = reason.DefaultValue is { } defaultValue
            ? discount.Value != defaultValue || discount.Type != (reason.DefaultType ?? discount.Type)
            : true; // a reason with no default: every discount is typed by hand

        if (!overridden)
            return;

        _auditLog.Add(AuditLogMappings.NewEntry(
            request.TenantId, request.BranchId, "DiscountGiven", nameof(Enrollment), enrollmentId.ToString(),
            discount.Note,
            before: reason.DefaultValue is null ? null : new { type = reason.DefaultType?.ToString(), value = reason.DefaultValue },
            after:  new { reason = discount.ReasonName, type = discount.Type.ToString(), value = discount.Value, student = pl.Student.Id },
            model.CreatedByEmail, model.CreatedByName));
    }

    private static string? Clean(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private Result<CheckoutResultDto> Fail(string why, Error error)
    {
        _logger.LogInformation("ConfirmCheckout: rejected — {Why}", why);
        return Result.Failure<CheckoutResultDto>(error);
    }
}
