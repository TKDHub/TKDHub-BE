using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Shared.Domain.Pagination;

namespace Dojo.Domain.Repositories;

public interface IBillingSettingsRepository
{
    /// <summary>The tenant's settings with its discount reasons and branch configs (tracked), or null until the owner first saves.</summary>
    Task<BillingSettings?> GetAsync(CancellationToken cancellationToken = default);
    void Add(BillingSettings settings);
    void Update(BillingSettings settings);
}

public interface IDocumentCounterRepository
{
    /// <summary>
    /// Gets (tracked) the counter for <paramref name="key"/>, creating it when it does not exist yet. The counter row is
    /// protected by a concurrency token: when two requests take it at once, one fails on save and must retry.
    /// </summary>
    Task<DocumentCounter> GetOrCreateAsync(string key, CancellationToken cancellationToken = default);
}

public interface IFamilyRepository
{
    Task<Family?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Family>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<PagedResult<Family>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);

    /// <summary>Registering a second brother starts by finding the family by phone, so a family is never created twice.</summary>
    Task<List<Family>> FindByPhoneAsync(string phone, Guid? branchId, CancellationToken cancellationToken = default);

    void Add(Family family);
    void Update(Family family);
}

public interface IStudentFreezeRepository
{
    /// <summary>A student's freezes, newest first. Tracked, so changes are saved.</summary>
    Task<List<StudentFreeze>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default);
    void Add(StudentFreeze freeze);
}

public interface IEnrollmentRepository
{
    Task<Enrollment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<List<Enrollment>> GetByInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default);

    /// <summary>The student's latest subscription that is not cancelled (by end date), or null.</summary>
    /// <summary>Every subscription of a student, newest first, cancelled ones included.</summary>
    Task<List<Enrollment>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default);
    Task<Enrollment?> GetLatestAsync(Guid studentId, CancellationToken cancellationToken = default);

    /// <summary>Enrollments of the given students that are not cancelled, newest first.</summary>
    Task<List<Enrollment>> GetActiveByStudentsAsync(IEnumerable<Guid> studentIds, CancellationToken cancellationToken = default);

    void Add(Enrollment enrollment);
    void Update(Enrollment enrollment);
}

public interface IInvoiceRepository
{
    /// <summary>The invoice with its lines, payments and enrollments (tracked).</summary>
    Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Invoice?> GetByNumberAsync(string number, CancellationToken cancellationToken = default);
    Task<List<Invoice>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default);
    Task<PagedResult<Invoice>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);

    /// <summary>A family's invoices that are issued and not fully paid, oldest due date first.</summary>
    Task<List<Invoice>> GetOpenByFamilyAsync(Guid familyId, CancellationToken cancellationToken = default);

    /// <summary>True when the student has an open invoice other than <paramref name="exceptInvoiceIds"/> (drives the Balance due badge).</summary>
    Task<bool> StudentHasOtherOpenInvoiceAsync(Guid studentId, IEnumerable<Guid> exceptInvoiceIds, CancellationToken cancellationToken = default);

    /// <summary>Sum of balances and the count of issued invoices that are not fully paid; optionally only those past due.</summary>
    Task<(decimal Total, int Count)> SumOpenBalanceAsync(Guid? branchId, DateOnly? dueBefore, CancellationToken cancellationToken = default);

    void Add(Invoice invoice);
    void Update(Invoice invoice);
}

public interface IPaymentRepository
{
    Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<Payment?> GetByReceiptNumberAsync(string receiptNumber, CancellationToken cancellationToken = default);
    Task<PagedResult<Payment>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Valid receipts received from <paramref name="from"/> to <paramref name="to"/> (both included): the sum and the count.
    /// Income counts receipts on the day they were received; voided receipts do not count.
    /// </summary>
    Task<(decimal Total, int Count)> SumValidAsync(Guid? branchId, DateOnly from, DateOnly to, PaymentMethodEnum? method, CancellationToken cancellationToken = default);

    void Add(Payment payment);
    void Update(Payment payment);
}

public interface ISavedRequestRepository
{
    Task<SavedRequest?> FindAsync(Guid requestId, CancellationToken cancellationToken = default);
    void Add(SavedRequest request);
}

public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<PagedResult<Expense>> GetPagedAsync(PagedRequest request, Guid? branchId, bool includeOwnerOnly, CancellationToken cancellationToken = default);

    /// <summary>Valid expenses paid from <paramref name="from"/> to <paramref name="to"/>: the sum and the count.</summary>
    Task<(decimal Total, int Count)> SumValidAsync(Guid? branchId, bool includeOwnerOnly, DateOnly from, DateOnly to, CancellationToken cancellationToken = default);

    void Add(Expense expense);
    void Update(Expense expense);
}

public interface IAuditLogRepository
{
    Task<PagedResult<AuditLogEntry>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default);
    void Add(AuditLogEntry entry);
}

public interface IStudentRankHistoryRepository
{
    Task<List<StudentRankHistory>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default);
    void Add(StudentRankHistory entry);
}
