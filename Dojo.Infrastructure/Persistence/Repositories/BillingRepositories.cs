using Dojo.Domain.Entities;
using Dojo.Domain.Enums;
using Dojo.Domain.Repositories;
using Microsoft.EntityFrameworkCore;
using Shared.Domain.Pagination;
using Shared.Infrastructure.Extensions;

namespace Dojo.Infrastructure.Persistence.Repositories;

// All of these work on tracked entities: modifying a loaded entity is enough, SaveChanges (one transaction per
// request) writes it. The Update methods only attach an entity that was loaded without tracking.

internal sealed class BillingSettingsRepository : IBillingSettingsRepository
{
    private readonly DojoDbContext _db;
    public BillingSettingsRepository(DojoDbContext db) => _db = db;

    public Task<BillingSettings?> GetAsync(CancellationToken cancellationToken = default)
        => _db.BillingSettings
            .Include(b => b.DiscountReasons)
            .Include(b => b.Branches)
            .FirstOrDefaultAsync(cancellationToken);

    public void Add(BillingSettings settings) => _db.BillingSettings.Add(settings);

    public void Update(BillingSettings settings)
    {
        if (_db.Entry(settings).State == EntityState.Detached)
            _db.BillingSettings.Update(settings);
    }
}

internal sealed class DocumentCounterRepository : IDocumentCounterRepository
{
    private readonly DojoDbContext _db;
    public DocumentCounterRepository(DojoDbContext db) => _db = db;

    public async Task<DocumentCounter> GetOrCreateAsync(string key, CancellationToken cancellationToken = default)
    {
        // A counter created earlier in this same request is tracked but not yet saved: find it first.
        var tracked = _db.ChangeTracker.Entries<DocumentCounter>()
            .Select(e => e.Entity)
            .FirstOrDefault(c => c.Key == key);

        if (tracked is not null)
            return tracked;

        var counter = await _db.DocumentCounters.FirstOrDefaultAsync(c => c.Key == key, cancellationToken);
        if (counter is not null)
            return counter;

        counter = new DocumentCounter { Key = key, CreatedOn = DateTimeOffset.UtcNow };
        _db.DocumentCounters.Add(counter);
        return counter;
    }
}

internal sealed class FamilyRepository : IFamilyRepository
{
    private readonly DojoDbContext _db;
    public FamilyRepository(DojoDbContext db) => _db = db;

    public Task<Family?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Families
            .Include(f => f.Guardians)
            .Include(f => f.Students)
            .FirstOrDefaultAsync(f => f.Id == id && f.StatusId == (short)Shared.Domain.Enums.EntityStatusEnum.Active, cancellationToken);

    public Task<List<Family>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.ToList();
        return _db.Families.Include(f => f.Guardians).Where(f => list.Contains(f.Id)).ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Family>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Families
            .Include(f => f.Guardians)
            .Where(f => f.StatusId == (short)Shared.Domain.Enums.EntityStatusEnum.Active);

        if (branchId.HasValue)
            query = query.Where(f => f.BranchId == branchId.Value);

        return await query.OrderBy(f => f.Name).ToPagedResultAsync(request, cancellationToken);
    }

    public Task<List<Family>> FindByPhoneAsync(string phone, Guid? branchId, CancellationToken cancellationToken = default)
    {
        var query = _db.Families
            .Include(f => f.Guardians)
            .Include(f => f.Students)
            .Where(f => f.StatusId == (short)Shared.Domain.Enums.EntityStatusEnum.Active
                     && f.Guardians.Any(g => g.Phone == phone));

        if (branchId.HasValue)
            query = query.Where(f => f.BranchId == branchId.Value);

        return query.OrderBy(f => f.Name).ToListAsync(cancellationToken);
    }

    public void Add(Family family) => _db.Families.Add(family);

    public void Update(Family family)
    {
        if (_db.Entry(family).State == EntityState.Detached)
            _db.Families.Update(family);
    }
}

internal sealed class StudentFreezeRepository : IStudentFreezeRepository
{
    private readonly DojoDbContext _db;
    public StudentFreezeRepository(DojoDbContext db) => _db = db;

    public Task<List<StudentFreeze>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
        => _db.StudentFreezes
            .Where(f => f.StudentId == studentId)
            .OrderByDescending(f => f.FromDate).ThenByDescending(f => f.CreatedOn)
            .ToListAsync(cancellationToken);

    public void Add(StudentFreeze freeze) => _db.StudentFreezes.Add(freeze);
}

internal sealed class EnrollmentRepository : IEnrollmentRepository
{
    private readonly DojoDbContext _db;
    public EnrollmentRepository(DojoDbContext db) => _db = db;

    public Task<Enrollment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Enrollments.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public Task<List<Enrollment>> GetByInvoiceAsync(Guid invoiceId, CancellationToken cancellationToken = default)
        => _db.Enrollments.Where(e => e.InvoiceId == invoiceId).ToListAsync(cancellationToken);

    public Task<List<Enrollment>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
        => _db.Enrollments.AsNoTracking()
            .Where(e => e.StudentId == studentId)
            .OrderByDescending(e => e.StartDate).ThenByDescending(e => e.CreatedOn)
            .ToListAsync(cancellationToken);

    public Task<Enrollment?> GetLatestAsync(Guid studentId, CancellationToken cancellationToken = default)
        => _db.Enrollments
            .Where(e => e.StudentId == studentId && !e.IsCancelled)
            .OrderByDescending(e => e.EndDate).ThenByDescending(e => e.CreatedOn)
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<Enrollment>> GetActiveByStudentsAsync(IEnumerable<Guid> studentIds, CancellationToken cancellationToken = default)
    {
        var ids = studentIds.ToList();
        return _db.Enrollments
            .Where(e => ids.Contains(e.StudentId) && !e.IsCancelled)
            .OrderByDescending(e => e.EndDate)
            .ToListAsync(cancellationToken);
    }

    public void Add(Enrollment enrollment) => _db.Enrollments.Add(enrollment);

    public void Update(Enrollment enrollment)
    {
        if (_db.Entry(enrollment).State == EntityState.Detached)
            _db.Enrollments.Update(enrollment);
    }
}

internal sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly DojoDbContext _db;
    public InvoiceRepository(DojoDbContext db) => _db = db;

    private IQueryable<Invoice> WithDetails()
        => _db.Invoices
            .Include(i => i.Lines)
            .Include(i => i.Payments)
            .Include(i => i.Enrollments);

    public Task<Invoice?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => WithDetails().FirstOrDefaultAsync(i => i.Id == id, cancellationToken);

    public Task<Invoice?> GetByNumberAsync(string number, CancellationToken cancellationToken = default)
        => WithDetails().FirstOrDefaultAsync(i => i.Number == number, cancellationToken);

    public Task<List<Invoice>> GetByIdsAsync(IEnumerable<Guid> ids, CancellationToken cancellationToken = default)
    {
        var list = ids.ToList();
        return WithDetails().Where(i => list.Contains(i.Id)).ToListAsync(cancellationToken);
    }

    public async Task<PagedResult<Invoice>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Invoices.AsQueryable();

        if (branchId.HasValue)
            query = query.Where(i => i.BranchId == branchId.Value);

        return await query
            .OrderByDescending(i => i.IssueDate).ThenByDescending(i => i.Number)
            .ToPagedResultAsync(request, cancellationToken);
    }

    public Task<List<Invoice>> GetOpenByFamilyAsync(Guid familyId, CancellationToken cancellationToken = default)
        => _db.Invoices
            .Include(i => i.Lines)
            .Where(i => i.FamilyId == familyId && i.Status == InvoiceStatusEnum.Issued && i.Balance > 0)
            .OrderBy(i => i.DueDate).ThenBy(i => i.IssueDate).ThenBy(i => i.CreatedOn).ThenBy(i => i.Number)
            .ToListAsync(cancellationToken);

    public Task<bool> StudentHasOtherOpenInvoiceAsync(Guid studentId, IEnumerable<Guid> exceptInvoiceIds, CancellationToken cancellationToken = default)
    {
        var except = exceptInvoiceIds.ToList();
        return _db.Invoices.AnyAsync(
            i => !except.Contains(i.Id)
              && i.Status == InvoiceStatusEnum.Issued
              && i.Balance > 0
              && i.Lines.Any(l => l.StudentId == studentId),
            cancellationToken);
    }

    public async Task<(decimal Total, int Count)> SumOpenBalanceAsync(Guid? branchId, DateOnly? dueBefore, CancellationToken cancellationToken = default)
    {
        var query = _db.Invoices.Where(i => i.Status == InvoiceStatusEnum.Issued && i.Balance > 0);

        if (branchId.HasValue)
            query = query.Where(i => i.BranchId == branchId.Value);

        if (dueBefore.HasValue)
            query = query.Where(i => i.DueDate < dueBefore.Value);

        var total = await query.SumAsync(i => (decimal?)i.Balance, cancellationToken) ?? 0m;
        var count = await query.CountAsync(cancellationToken);
        return (total, count);
    }

    public void Add(Invoice invoice) => _db.Invoices.Add(invoice);

    public void Update(Invoice invoice)
    {
        if (_db.Entry(invoice).State == EntityState.Detached)
            _db.Invoices.Update(invoice);
    }
}

internal sealed class SavedRequestRepository : ISavedRequestRepository
{
    private readonly DojoDbContext _db;
    public SavedRequestRepository(DojoDbContext db) => _db = db;

    public Task<SavedRequest?> FindAsync(Guid requestId, CancellationToken cancellationToken = default)
        => _db.SavedRequests.AsNoTracking().FirstOrDefaultAsync(r => r.RequestId == requestId, cancellationToken);

    public void Add(SavedRequest request) => _db.SavedRequests.Add(request);
}

internal sealed class PaymentRepository : IPaymentRepository
{
    private readonly DojoDbContext _db;
    public PaymentRepository(DojoDbContext db) => _db = db;

    public Task<Payment?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Payments.Include(p => p.Invoice).FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

    public Task<Payment?> GetByReceiptNumberAsync(string receiptNumber, CancellationToken cancellationToken = default)
        => _db.Payments.Include(p => p.Invoice).FirstOrDefaultAsync(p => p.ReceiptNumber == receiptNumber, cancellationToken);

    public async Task<PagedResult<Payment>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.Payments.Include(p => p.Invoice).AsQueryable();

        if (branchId.HasValue)
            query = query.Where(p => p.BranchId == branchId.Value);

        return await query
            .OrderByDescending(p => p.PaidOn).ThenByDescending(p => p.ReceiptNumber)
            .ToPagedResultAsync(request, cancellationToken);
    }

    public async Task<(decimal Total, int Count)> SumValidAsync(
        Guid? branchId, DateOnly from, DateOnly to, PaymentMethodEnum? method, CancellationToken cancellationToken = default)
    {
        var query = _db.Payments.Where(p => p.Status == RecordStatusEnum.Valid && p.PaidOn >= from && p.PaidOn <= to);

        if (branchId.HasValue)
            query = query.Where(p => p.BranchId == branchId.Value);

        if (method.HasValue)
            query = query.Where(p => p.Method == method.Value);

        var total = await query.SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;
        var count = await query.CountAsync(cancellationToken);
        return (total, count);
    }

    public void Add(Payment payment) => _db.Payments.Add(payment);

    public void Update(Payment payment)
    {
        if (_db.Entry(payment).State == EntityState.Detached)
            _db.Payments.Update(payment);
    }
}

internal sealed class ExpenseRepository : IExpenseRepository
{
    private readonly DojoDbContext _db;
    public ExpenseRepository(DojoDbContext db) => _db = db;

    public Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => _db.Expenses.FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<PagedResult<Expense>> GetPagedAsync(
        PagedRequest request, Guid? branchId, bool includeOwnerOnly, CancellationToken cancellationToken = default)
    {
        var query = _db.Expenses.AsQueryable();

        if (branchId.HasValue)
            query = query.Where(e => e.BranchId == branchId.Value);

        // Rules are not filters: a manager's lists always ask for ownerOnly == false.
        if (!includeOwnerOnly)
            query = query.Where(e => !e.OwnerOnly);

        return await query
            .OrderByDescending(e => e.Date).ThenByDescending(e => e.CreatedOn)
            .ToPagedResultAsync(request, cancellationToken);
    }

    public async Task<(decimal Total, int Count)> SumValidAsync(
        Guid? branchId, bool includeOwnerOnly, DateOnly from, DateOnly to, CancellationToken cancellationToken = default)
    {
        var query = _db.Expenses.Where(e => e.Status == RecordStatusEnum.Valid && e.Date >= from && e.Date <= to);

        if (branchId.HasValue)
            query = query.Where(e => e.BranchId == branchId.Value);

        if (!includeOwnerOnly)
            query = query.Where(e => !e.OwnerOnly);

        var total = await query.SumAsync(e => (decimal?)e.Amount, cancellationToken) ?? 0m;
        var count = await query.CountAsync(cancellationToken);
        return (total, count);
    }

    public void Add(Expense expense) => _db.Expenses.Add(expense);

    public void Update(Expense expense)
    {
        if (_db.Entry(expense).State == EntityState.Detached)
            _db.Expenses.Update(expense);
    }
}

internal sealed class AuditLogRepository : IAuditLogRepository
{
    private readonly DojoDbContext _db;
    public AuditLogRepository(DojoDbContext db) => _db = db;

    public async Task<PagedResult<AuditLogEntry>> GetPagedAsync(PagedRequest request, Guid? branchId = null, CancellationToken cancellationToken = default)
    {
        var query = _db.AuditLog.AsQueryable();

        if (branchId.HasValue)
            query = query.Where(a => a.BranchId == branchId.Value);

        return await query.OrderByDescending(a => a.CreatedOn).ToPagedResultAsync(request, cancellationToken);
    }

    public void Add(AuditLogEntry entry) => _db.AuditLog.Add(entry);
}

internal sealed class StudentRankHistoryRepository : IStudentRankHistoryRepository
{
    private readonly DojoDbContext _db;
    public StudentRankHistoryRepository(DojoDbContext db) => _db = db;

    public Task<List<StudentRankHistory>> GetByStudentAsync(Guid studentId, CancellationToken cancellationToken = default)
        => _db.StudentRankHistory
            .Where(r => r.StudentId == studentId)
            .OrderByDescending(r => r.Date).ThenByDescending(r => r.CreatedOn)
            .ToListAsync(cancellationToken);

    public void Add(StudentRankHistory entry) => _db.StudentRankHistory.Add(entry);
}
