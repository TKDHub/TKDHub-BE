using Dojo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dojo.Infrastructure.Persistence.Configurations;

internal sealed class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> builder)
    {
        builder.ToTable("Enrollments");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.BranchId).IsRequired();
        builder.Property(e => e.PlanName).IsRequired().HasMaxLength(200);
        builder.Property(e => e.Kind).IsRequired().HasConversion<short>();
        builder.Property(e => e.DiscountType).HasConversion<short?>();
        builder.Property(e => e.DiscountReasonName).HasMaxLength(100);
        builder.Property(e => e.DiscountNote).HasMaxLength(300);
        builder.Property(e => e.DiscountByEmail).HasMaxLength(150);
        builder.Property(e => e.BusPickupArea).HasMaxLength(200);
        builder.Property(e => e.CancelledByEmail).HasMaxLength(150);
        builder.Property(e => e.CancelledByName).HasMaxLength(150);

        foreach (var money in new[] { nameof(Enrollment.PlanPrice), nameof(Enrollment.DiscountValue), nameof(Enrollment.DiscountAmount),
                                      nameof(Enrollment.PlanFee), nameof(Enrollment.BusMonthlyAmount), nameof(Enrollment.BusAmount),
                                      nameof(Enrollment.RegistrationFee), nameof(Enrollment.Total) })
            builder.Property(money).HasColumnType("decimal(18,3)");

        builder.HasOne(e => e.Student)
            .WithMany()
            .HasForeignKey(e => e.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Invoice)
            .WithMany(i => i.Enrollments)
            .HasForeignKey(e => e.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => new { e.TenantId, e.BranchId, e.StudentId, e.EndDate })
            .HasDatabaseName("IX_Enrollments_Tenant_Branch_Student_EndDate");

        builder.HasIndex(e => e.InvoiceId)
            .HasDatabaseName("IX_Enrollments_InvoiceId");

        builder.Property(e => e.StatusId).IsRequired();
        builder.Property(e => e.CreatedOn).IsRequired();
        builder.Property(e => e.CreatedByEmail).IsRequired();
        builder.Property(e => e.CreatedByName).IsRequired();
    }
}

internal sealed class InvoiceConfiguration : IEntityTypeConfiguration<Invoice>
{
    public void Configure(EntityTypeBuilder<Invoice> builder)
    {
        builder.ToTable("Invoices");
        builder.HasKey(i => i.Id);

        builder.Property(i => i.Number).IsRequired().HasMaxLength(40);
        builder.Property(i => i.Series).IsRequired().HasMaxLength(10);
        builder.Property(i => i.BranchId).IsRequired();
        builder.Property(i => i.BillToFamilyName).IsRequired().HasMaxLength(200);
        builder.Property(i => i.BillToGuardianName).HasMaxLength(150);
        builder.Property(i => i.BillToPhone).HasMaxLength(20);
        builder.Property(i => i.LastReceiptNumber).HasMaxLength(40);
        builder.Property(i => i.VoidedByEmail).HasMaxLength(150);
        builder.Property(i => i.VoidedByName).HasMaxLength(150);
        builder.Property(i => i.VoidReason).HasMaxLength(50);
        builder.Property(i => i.VoidNote).HasMaxLength(300);

        builder.Property(i => i.Kind).IsRequired().HasConversion<short>();
        builder.Property(i => i.PaymentStatus).IsRequired().HasConversion<short>();
        builder.Property(i => i.Status).IsRequired().HasConversion<short>();

        builder.Property(i => i.Total).HasColumnType("decimal(18,3)");
        builder.Property(i => i.AmountPaid).HasColumnType("decimal(18,3)");
        builder.Property(i => i.Balance).HasColumnType("decimal(18,3)");

        // The number is also its identity in the app: the database itself refuses a duplicate.
        builder.HasIndex(i => new { i.TenantId, i.Number })
            .IsUnique()
            .HasDatabaseName("IX_Invoices_TenantId_Number");

        builder.HasIndex(i => new { i.TenantId, i.BranchId, i.IssueDate })
            .HasDatabaseName("IX_Invoices_Tenant_Branch_IssueDate");

        builder.HasIndex(i => new { i.TenantId, i.BranchId, i.PaymentStatus, i.DueDate })
            .HasDatabaseName("IX_Invoices_Tenant_Branch_PaymentStatus_DueDate");

        builder.HasIndex(i => new { i.FamilyId, i.BranchId, i.IssueDate })
            .HasDatabaseName("IX_Invoices_Family_Branch_IssueDate");

        builder.HasMany(i => i.Lines)
            .WithOne(l => l.Invoice)
            .HasForeignKey(l => l.InvoiceId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(i => i.Payments)
            .WithOne(p => p.Invoice)
            .HasForeignKey(p => p.InvoiceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Property(i => i.StatusId).IsRequired();
        builder.Property(i => i.CreatedOn).IsRequired();
        builder.Property(i => i.CreatedByEmail).IsRequired();
        builder.Property(i => i.CreatedByName).IsRequired();
    }
}

internal sealed class InvoiceLineConfiguration : IEntityTypeConfiguration<InvoiceLine>
{
    public void Configure(EntityTypeBuilder<InvoiceLine> builder)
    {
        builder.ToTable("InvoiceLines");
        builder.HasKey(l => l.Id);

        builder.Property(l => l.BranchId).IsRequired();
        builder.Property(l => l.Type).IsRequired().HasConversion<short>();
        builder.Property(l => l.Description).IsRequired().HasMaxLength(300);
        builder.Property(l => l.Amount).HasColumnType("decimal(18,3)");

        builder.HasIndex(l => l.InvoiceId).HasDatabaseName("IX_InvoiceLines_InvoiceId");

        builder.Property(l => l.StatusId).IsRequired();
        builder.Property(l => l.CreatedOn).IsRequired();
        builder.Property(l => l.CreatedByEmail).IsRequired();
        builder.Property(l => l.CreatedByName).IsRequired();
    }
}

internal sealed class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.ToTable("Payments");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.ReceiptNumber).IsRequired().HasMaxLength(40);
        builder.Property(p => p.Series).IsRequired().HasMaxLength(10);
        builder.Property(p => p.BranchId).IsRequired();
        builder.Property(p => p.Amount).HasColumnType("decimal(18,3)");
        builder.Property(p => p.Method).IsRequired().HasConversion<short>();
        builder.Property(p => p.Status).IsRequired().HasConversion<short>();
        builder.Property(p => p.Reference).HasMaxLength(100);
        builder.Property(p => p.Note).HasMaxLength(300);
        builder.Property(p => p.VoidedByEmail).HasMaxLength(150);
        builder.Property(p => p.VoidedByName).HasMaxLength(150);
        builder.Property(p => p.VoidReason).HasMaxLength(50);
        builder.Property(p => p.VoidNote).HasMaxLength(300);

        builder.HasIndex(p => new { p.TenantId, p.ReceiptNumber })
            .IsUnique()
            .HasDatabaseName("IX_Payments_TenantId_ReceiptNumber");

        // Income counts receipts by the day they were received.
        builder.HasIndex(p => new { p.TenantId, p.BranchId, p.Status, p.PaidOn })
            .HasDatabaseName("IX_Payments_Tenant_Branch_Status_PaidOn");

        builder.HasIndex(p => p.InvoiceId).HasDatabaseName("IX_Payments_InvoiceId");

        builder.Property(p => p.StatusId).IsRequired();
        builder.Property(p => p.CreatedOn).IsRequired();
        builder.Property(p => p.CreatedByEmail).IsRequired();
        builder.Property(p => p.CreatedByName).IsRequired();
    }
}

internal sealed class SavedRequestConfiguration : IEntityTypeConfiguration<SavedRequest>
{
    public void Configure(EntityTypeBuilder<SavedRequest> builder)
    {
        builder.ToTable("SavedRequests");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Operation).IsRequired().HasMaxLength(20);
        builder.Property(r => r.Result).IsRequired().HasMaxLength(400);

        // One save per request id: two copies arriving together cannot both be stored.
        builder.HasIndex(r => new { r.TenantId, r.RequestId })
            .IsUnique()
            .HasDatabaseName("IX_SavedRequests_TenantId_RequestId");

        builder.Property(r => r.StatusId).IsRequired();
        builder.Property(r => r.CreatedOn).IsRequired();
        builder.Property(r => r.CreatedByEmail).IsRequired();
        builder.Property(r => r.CreatedByName).IsRequired();
    }
}

internal sealed class StudentFreezeConfiguration : IEntityTypeConfiguration<StudentFreeze>
{
    public void Configure(EntityTypeBuilder<StudentFreeze> builder)
    {
        builder.ToTable("StudentFreezes");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.BranchId).IsRequired();
        builder.Property(f => f.Reason).IsRequired().HasConversion<short>();
        builder.Property(f => f.Note).HasMaxLength(300);
        builder.Property(f => f.FrozenByEmail).HasMaxLength(150);
        builder.Property(f => f.FrozenByName).HasMaxLength(150);
        builder.Property(f => f.BackByEmail).HasMaxLength(150);
        builder.Property(f => f.BackByName).HasMaxLength(150);

        builder.HasIndex(f => f.StudentId).HasDatabaseName("IX_StudentFreezes_StudentId");

        builder.Property(f => f.StatusId).IsRequired();
        builder.Property(f => f.CreatedOn).IsRequired();
        builder.Property(f => f.CreatedByEmail).IsRequired();
        builder.Property(f => f.CreatedByName).IsRequired();
    }
}

internal sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.BranchId).IsRequired();
        builder.Property(e => e.Category).IsRequired().HasConversion<short>();
        builder.Property(e => e.Method).IsRequired().HasConversion<short>();
        builder.Property(e => e.Status).IsRequired().HasConversion<short>();
        builder.Property(e => e.Amount).HasColumnType("decimal(18,3)");
        builder.Property(e => e.PaidTo).HasMaxLength(60);
        builder.Property(e => e.Note).HasMaxLength(300);
        builder.Property(e => e.PhotoUrl).HasMaxLength(500);
        builder.Property(e => e.VoidedByEmail).HasMaxLength(150);
        builder.Property(e => e.VoidedByName).HasMaxLength(150);
        builder.Property(e => e.VoidReason).HasMaxLength(50);
        builder.Property(e => e.VoidNote).HasMaxLength(300);

        builder.HasIndex(e => new { e.TenantId, e.BranchId, e.Date })
            .HasDatabaseName("IX_Expenses_Tenant_Branch_Date");

        builder.HasIndex(e => new { e.TenantId, e.BranchId, e.OwnerOnly, e.Date })
            .HasDatabaseName("IX_Expenses_Tenant_Branch_OwnerOnly_Date");

        builder.Property(e => e.StatusId).IsRequired();
        builder.Property(e => e.CreatedOn).IsRequired();
        builder.Property(e => e.CreatedByEmail).IsRequired();
        builder.Property(e => e.CreatedByName).IsRequired();
    }
}
