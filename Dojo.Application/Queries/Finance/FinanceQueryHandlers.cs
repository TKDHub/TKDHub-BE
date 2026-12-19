using Dojo.Application.Dtos.Billing;
using Dojo.Application.Dtos.Finance;
using Dojo.Application.Dtos.Invoices;
using Dojo.Application.Mappings.Billing;
using Dojo.Application.Mappings.Finance;
using Dojo.Application.Mappings.Invoices;
using Dojo.Domain.Constants;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Dojo.Domain.Services;
using Microsoft.Extensions.Logging;
using Shared.Application.Contracts;
using Shared.Application.Messaging;
using Shared.Domain.Pagination;
using Shared.Domain.Primitives;

namespace Dojo.Application.Queries.Finance;

/// <summary>A manager sees their own branch only; the owner sees every branch (or the one in X-Branch-Id).</summary>
internal static class FinanceScope
{
    public static Guid? BranchFor(IUserContext user, IBranchContext branch)
        => user.IsSuperAdmin ? null : branch.BranchId;
}

// ── Invoices ────────────────────────────────────────────────────────────────────────────────────────
public sealed record GetInvoiceByIdQuery(Guid InvoiceId) : IQuery<InvoiceDto>;

internal sealed class GetInvoiceByIdQueryHandler : IQueryHandler<GetInvoiceByIdQuery, InvoiceDto>
{
    private readonly IInvoiceRepository _invoices;
    private readonly IBillingSettingsRepository _settings;
    private readonly TimeProvider _time;
    private readonly ILogger<GetInvoiceByIdQueryHandler> _logger;

    public GetInvoiceByIdQueryHandler(IInvoiceRepository invoices, IBillingSettingsRepository settings, TimeProvider time, ILogger<GetInvoiceByIdQueryHandler> logger)
    {
        _invoices = invoices;
        _settings = settings;
        _time     = time;
        _logger   = logger;
    }

    public async Task<Result<InvoiceDto>> Handle(GetInvoiceByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetInvoiceById: looking up {InvoiceId}", request.InvoiceId);

        var invoice = await _invoices.GetByIdAsync(request.InvoiceId, cancellationToken);
        if (invoice is null)
        {
            _logger.LogInformation("GetInvoiceById: {InvoiceId} not found", request.InvoiceId);
            return Result.Failure<InvoiceDto>(InvoiceErrors.NotFound);
        }

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        return Result.Success(invoice.ToDto(currency, BusinessClock.Today(_time)));
    }
}

public sealed record GetInvoiceByNumberQuery(string Number) : IQuery<InvoiceDto>;

/// <summary>Finds an invoice by its number (<c>DTA-2026-00042</c>); the search box on the Invoices tab.</summary>
internal sealed class GetInvoiceByNumberQueryHandler : IQueryHandler<GetInvoiceByNumberQuery, InvoiceDto>
{
    private readonly IInvoiceRepository _invoices;
    private readonly IBillingSettingsRepository _settings;
    private readonly TimeProvider _time;
    private readonly ILogger<GetInvoiceByNumberQueryHandler> _logger;

    public GetInvoiceByNumberQueryHandler(IInvoiceRepository invoices, IBillingSettingsRepository settings, TimeProvider time, ILogger<GetInvoiceByNumberQueryHandler> logger)
    {
        _invoices = invoices;
        _settings = settings;
        _time     = time;
        _logger   = logger;
    }

    public async Task<Result<InvoiceDto>> Handle(GetInvoiceByNumberQuery request, CancellationToken cancellationToken)
    {
        var number = request.Number.Trim().ToUpperInvariant();
        _logger.LogInformation("GetInvoiceByNumber: looking up {Number}", number);

        var invoice = await _invoices.GetByNumberAsync(number, cancellationToken);
        if (invoice is null)
        {
            _logger.LogInformation("GetInvoiceByNumber: {Number} not found", number);
            return Result.Failure<InvoiceDto>(InvoiceErrors.NotFound);
        }

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        return Result.Success(invoice.ToDto(currency, BusinessClock.Today(_time)));
    }
}

public sealed record GetAllInvoicesQuery(PagedRequest Request) : IQuery<PagedResult<InvoiceDto>>;

internal sealed class GetAllInvoicesQueryHandler : IQueryHandler<GetAllInvoicesQuery, PagedResult<InvoiceDto>>
{
    private readonly IInvoiceRepository _invoices;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext _userContext;
    private readonly IBranchContext _branchContext;
    private readonly TimeProvider _time;
    private readonly ILogger<GetAllInvoicesQueryHandler> _logger;

    public GetAllInvoicesQueryHandler(
        IInvoiceRepository invoices, IBillingSettingsRepository settings, IUserContext userContext,
        IBranchContext branchContext, TimeProvider time, ILogger<GetAllInvoicesQueryHandler> logger)
    {
        _invoices      = invoices;
        _settings      = settings;
        _userContext   = userContext;
        _branchContext = branchContext;
        _time          = time;
        _logger        = logger;
    }

    public async Task<Result<PagedResult<InvoiceDto>>> Handle(GetAllInvoicesQuery request, CancellationToken cancellationToken)
    {
        var branchId = FinanceScope.BranchFor(_userContext, _branchContext);
        _logger.LogInformation("GetAllInvoices: querying page {Page}, branch scope {BranchId}", request.Request.Page, branchId);

        var result   = await _invoices.GetPagedAsync(request.Request, branchId, cancellationToken);
        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        var today    = BusinessClock.Today(_time);

        _logger.LogInformation("GetAllInvoices: returned {Count} of {Total}", result.Items.Count, result.TotalCount);
        return Result.Success(PagedResult<InvoiceDto>.Create(
            result.Items.Select(i => i.ToDto(currency, today)).ToList(), result.TotalCount, result.Page, result.PageSize));
    }
}

// ── A family's balance ──────────────────────────────────────────────────────────────────────────────
public sealed record GetFamilyBalanceQuery(Guid FamilyId) : IQuery<FamilyBalanceDto>;

/// <summary>What a family still owes: its open invoices, oldest due date first, for the "Pay family balance" sheet.</summary>
internal sealed class GetFamilyBalanceQueryHandler : IQueryHandler<GetFamilyBalanceQuery, FamilyBalanceDto>
{
    private readonly IFamilyRepository _families;
    private readonly IInvoiceRepository _invoices;
    private readonly IBillingSettingsRepository _settings;
    private readonly TimeProvider _time;
    private readonly ILogger<GetFamilyBalanceQueryHandler> _logger;

    public GetFamilyBalanceQueryHandler(
        IFamilyRepository families, IInvoiceRepository invoices, IBillingSettingsRepository settings,
        TimeProvider time, ILogger<GetFamilyBalanceQueryHandler> logger)
    {
        _families = families;
        _invoices = invoices;
        _settings = settings;
        _time     = time;
        _logger   = logger;
    }

    public async Task<Result<FamilyBalanceDto>> Handle(GetFamilyBalanceQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetFamilyBalance: family {FamilyId}", request.FamilyId);

        if (await _families.GetByIdAsync(request.FamilyId, cancellationToken) is null)
        {
            _logger.LogInformation("GetFamilyBalance: family {FamilyId} not found", request.FamilyId);
            return Result.Failure<FamilyBalanceDto>(FamilyErrors.NotFound);
        }

        var open     = await _invoices.GetOpenByFamilyAsync(request.FamilyId, cancellationToken);
        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        var today    = BusinessClock.Today(_time);

        return Result.Success(new FamilyBalanceDto
        {
            FamilyId     = request.FamilyId,
            Currency     = currency,
            TotalDue     = open.Sum(i => i.Balance),
            OverdueDue   = open.Where(i => i.IsOverdue(today)).Sum(i => i.Balance),
            OpenInvoices = open.Count,
            Invoices     = open.Select(i => new FamilyBalanceInvoiceDto
            {
                InvoiceId = i.Id,
                Number    = i.Number,
                IssueDate = i.IssueDate,
                DueDate   = i.DueDate,
                Total     = i.Total,
                Balance   = i.Balance,
                IsOverdue = i.IsOverdue(today)
            }).ToList()
        });
    }
}

// ── Payments (receipts) ─────────────────────────────────────────────────────────────────────────────
public sealed record GetPaymentByIdQuery(Guid PaymentId) : IQuery<PaymentDto>;

internal sealed class GetPaymentByIdQueryHandler : IQueryHandler<GetPaymentByIdQuery, PaymentDto>
{
    private readonly IPaymentRepository _payments;
    private readonly IBillingSettingsRepository _settings;
    private readonly ILogger<GetPaymentByIdQueryHandler> _logger;

    public GetPaymentByIdQueryHandler(IPaymentRepository payments, IBillingSettingsRepository settings, ILogger<GetPaymentByIdQueryHandler> logger)
    {
        _payments = payments;
        _settings = settings;
        _logger   = logger;
    }

    public async Task<Result<PaymentDto>> Handle(GetPaymentByIdQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetPaymentById: looking up {PaymentId}", request.PaymentId);

        var payment = await _payments.GetByIdAsync(request.PaymentId, cancellationToken);
        if (payment is null)
        {
            _logger.LogInformation("GetPaymentById: {PaymentId} not found", request.PaymentId);
            return Result.Failure<PaymentDto>(PaymentErrors.NotFound);
        }

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";
        return Result.Success(payment.ToDto(currency));
    }
}

public sealed record GetAllPaymentsQuery(PagedRequest Request) : IQuery<PagedResult<PaymentDto>>;

internal sealed class GetAllPaymentsQueryHandler : IQueryHandler<GetAllPaymentsQuery, PagedResult<PaymentDto>>
{
    private readonly IPaymentRepository _payments;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext _userContext;
    private readonly IBranchContext _branchContext;
    private readonly ILogger<GetAllPaymentsQueryHandler> _logger;

    public GetAllPaymentsQueryHandler(
        IPaymentRepository payments, IBillingSettingsRepository settings, IUserContext userContext,
        IBranchContext branchContext, ILogger<GetAllPaymentsQueryHandler> logger)
    {
        _payments      = payments;
        _settings      = settings;
        _userContext   = userContext;
        _branchContext = branchContext;
        _logger        = logger;
    }

    public async Task<Result<PagedResult<PaymentDto>>> Handle(GetAllPaymentsQuery request, CancellationToken cancellationToken)
    {
        var branchId = FinanceScope.BranchFor(_userContext, _branchContext);
        _logger.LogInformation("GetAllPayments: querying page {Page}, branch scope {BranchId}", request.Request.Page, branchId);

        var result   = await _payments.GetPagedAsync(request.Request, branchId, cancellationToken);
        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";

        _logger.LogInformation("GetAllPayments: returned {Count} of {Total}", result.Items.Count, result.TotalCount);
        return Result.Success(PagedResult<PaymentDto>.Create(
            result.Items.Select(p => p.ToDto(currency)).ToList(), result.TotalCount, result.Page, result.PageSize));
    }
}

// ── Expenses ────────────────────────────────────────────────────────────────────────────────────────
public sealed record GetAllExpensesQuery(PagedRequest Request) : IQuery<PagedResult<ExpenseDto>>;

/// <summary>The Expenses list. Salaries (owner only) never reach a manager's list.</summary>
internal sealed class GetAllExpensesQueryHandler : IQueryHandler<GetAllExpensesQuery, PagedResult<ExpenseDto>>
{
    private readonly IExpenseRepository _expenses;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext _userContext;
    private readonly IBranchContext _branchContext;
    private readonly ILogger<GetAllExpensesQueryHandler> _logger;

    public GetAllExpensesQueryHandler(
        IExpenseRepository expenses, IBillingSettingsRepository settings, IUserContext userContext,
        IBranchContext branchContext, ILogger<GetAllExpensesQueryHandler> logger)
    {
        _expenses      = expenses;
        _settings      = settings;
        _userContext   = userContext;
        _branchContext = branchContext;
        _logger        = logger;
    }

    public async Task<Result<PagedResult<ExpenseDto>>> Handle(GetAllExpensesQuery request, CancellationToken cancellationToken)
    {
        var branchId = FinanceScope.BranchFor(_userContext, _branchContext);
        _logger.LogInformation("GetAllExpenses: querying page {Page}, branch scope {BranchId}", request.Request.Page, branchId);

        var result   = await _expenses.GetPagedAsync(request.Request, branchId, _userContext.IsSuperAdmin, cancellationToken);
        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";

        _logger.LogInformation("GetAllExpenses: returned {Count} of {Total}", result.Items.Count, result.TotalCount);
        return Result.Success(PagedResult<ExpenseDto>.Create(
            result.Items.Select(e => e.ToDto(currency)).ToList(), result.TotalCount, result.Page, result.PageSize));
    }
}

// ── The money tab's summary ─────────────────────────────────────────────────────────────────────────
public sealed record GetFinanceSummaryQuery : IQuery<FinanceSummaryDto>;

/// <summary>
/// Income this month by method against the same days last month, what is still to collect, what is overdue, expenses and
/// what is left after them (docs §10). Income counts receipts on the day received; expenses on the day paid; voided
/// records never count. A manager's expense totals leave salaries out.
/// </summary>
internal sealed class GetFinanceSummaryQueryHandler : IQueryHandler<GetFinanceSummaryQuery, FinanceSummaryDto>
{
    private readonly IPaymentRepository _payments;
    private readonly IInvoiceRepository _invoices;
    private readonly IExpenseRepository _expenses;
    private readonly IBillingSettingsRepository _settings;
    private readonly IUserContext _userContext;
    private readonly IBranchContext _branchContext;
    private readonly TimeProvider _time;
    private readonly ILogger<GetFinanceSummaryQueryHandler> _logger;

    public GetFinanceSummaryQueryHandler(
        IPaymentRepository payments, IInvoiceRepository invoices, IExpenseRepository expenses,
        IBillingSettingsRepository settings, IUserContext userContext, IBranchContext branchContext,
        TimeProvider time, ILogger<GetFinanceSummaryQueryHandler> logger)
    {
        _payments      = payments;
        _invoices      = invoices;
        _expenses      = expenses;
        _settings      = settings;
        _userContext   = userContext;
        _branchContext = branchContext;
        _time          = time;
        _logger        = logger;
    }

    public async Task<Result<FinanceSummaryDto>> Handle(GetFinanceSummaryQuery request, CancellationToken cancellationToken)
    {
        var branchId = FinanceScope.BranchFor(_userContext, _branchContext);
        var today    = BusinessClock.Today(_time);
        _logger.LogInformation("GetFinanceSummary: computing for {Today}, branch scope {BranchId}", today, branchId);

        var monthStart = new DateOnly(today.Year, today.Month, 1);

        // "The same days last month": day 1 up to the same day number, capped at that month's length.
        var lastStart = monthStart.AddMonths(-1);
        var lastEnd   = new DateOnly(lastStart.Year, lastStart.Month, Math.Min(today.Day, DateTime.DaysInMonth(lastStart.Year, lastStart.Month)));

        var income     = await _payments.SumValidAsync(branchId, monthStart, today, null, cancellationToken);
        var lastIncome = await _payments.SumValidAsync(branchId, lastStart, lastEnd, null, cancellationToken);

        var byMethod = new Dictionary<string, decimal>();
        foreach (var method in Enum.GetValues<PaymentMethodEnum>())
        {
            var part = await _payments.SumValidAsync(branchId, monthStart, today, method, cancellationToken);
            if (part.Total > 0)
                byMethod[method.ToString()] = part.Total;
        }

        var open    = await _invoices.SumOpenBalanceAsync(branchId, null, cancellationToken);
        var overdue = await _invoices.SumOpenBalanceAsync(branchId, today, cancellationToken);
        var spent   = await _expenses.SumValidAsync(branchId, _userContext.IsSuperAdmin, monthStart, today, cancellationToken);

        var currency = (await _settings.GetAsync(cancellationToken))?.Currency ?? "JOD";

        return Result.Success(new FinanceSummaryDto
        {
            Currency                = currency,
            Today                   = today,
            MonthStart              = monthStart,
            IncomeThisMonth         = income.Total,
            ReceiptsThisMonth       = income.Count,
            IncomeSameDaysLastMonth = lastIncome.Total,
            IncomeByMethod          = byMethod,
            StillToCollect          = open.Total,
            OpenInvoiceCount        = open.Count,
            Overdue                 = overdue.Total,
            OverdueInvoiceCount     = overdue.Count,
            ExpensesThisMonth       = spent.Total,
            ExpenseCount            = spent.Count,
            LeftAfterExpenses       = income.Total - spent.Total
        });
    }
}

// ── Audit log (owner only) ──────────────────────────────────────────────────────────────────────────
public sealed record GetAuditLogQuery(PagedRequest Request) : IQuery<PagedResult<AuditLogDto>>;

internal sealed class GetAuditLogQueryHandler : IQueryHandler<GetAuditLogQuery, PagedResult<AuditLogDto>>
{
    private readonly IAuditLogRepository _auditLog;
    private readonly IUserContext _userContext;
    private readonly ILogger<GetAuditLogQueryHandler> _logger;

    public GetAuditLogQueryHandler(IAuditLogRepository auditLog, IUserContext userContext, ILogger<GetAuditLogQueryHandler> logger)
    {
        _auditLog    = auditLog;
        _userContext = userContext;
        _logger      = logger;
    }

    public async Task<Result<PagedResult<AuditLogDto>>> Handle(GetAuditLogQuery request, CancellationToken cancellationToken)
    {
        _logger.LogInformation("GetAuditLog: querying page {Page}", request.Request.Page);

        var result = await _auditLog.GetPagedAsync(request.Request, null, cancellationToken);

        _logger.LogInformation("GetAuditLog: returned {Count} of {Total}", result.Items.Count, result.TotalCount);
        return Result.Success(PagedResult<AuditLogDto>.Create(
            result.Items.Select(a => a.ToDto()).ToList(), result.TotalCount, result.Page, result.PageSize));
    }
}
