using Dojo.Domain.Entities;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Shared.Application.Contracts;
using Shared.Infrastructure.Persistence;

namespace Dojo.Infrastructure.Persistence;

public sealed class DojoDbContext : BaseDbContext
{
    public DojoDbContext(DbContextOptions<DojoDbContext> options, ITenantContext tenantContext, IHttpContextAccessor httpContextAccessor, IBranchContext branchContext)
        : base(options, tenantContext, httpContextAccessor, branchContext)
    {
    }

    public DbSet<Student>            Students            { get; set; }
    public DbSet<SubscriptionPlan>   SubscriptionPlans   { get; set; }
    public DbSet<IncomeInvoice>      IncomeInvoices      { get; set; }
    public DbSet<IncomeTransaction>  IncomeTransactions  { get; set; }
    public DbSet<OutcomeInvoice>     OutcomeInvoices     { get; set; }
    public DbSet<Class>              Classes             { get; set; }
    public DbSet<StudentActivityLog> StudentActivityLogs { get; set; }

    // ── Billing (docs/students-and-billing.md) ───────────────────
    public DbSet<BillingSettings>      BillingSettings      { get; set; }
    public DbSet<DiscountReason>       DiscountReasons      { get; set; }
    public DbSet<BranchBillingConfig>  BranchBillingConfigs { get; set; }
    public DbSet<DocumentCounter>      DocumentCounters     { get; set; }
    public DbSet<Family>               Families             { get; set; }
    public DbSet<FamilyGuardian>       FamilyGuardians      { get; set; }
    public DbSet<Enrollment>           Enrollments          { get; set; }
    public DbSet<Invoice>              Invoices             { get; set; }
    public DbSet<InvoiceLine>          InvoiceLines         { get; set; }
    public DbSet<Payment>              Payments             { get; set; }
    public DbSet<Expense>              Expenses             { get; set; }
    public DbSet<AuditLogEntry>        AuditLog             { get; set; }
    public DbSet<StudentRankHistory>   StudentRankHistory   { get; set; }
    public DbSet<SavedRequest>         SavedRequests        { get; set; }
    public DbSet<StudentFreeze>        StudentFreezes       { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(DojoDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
