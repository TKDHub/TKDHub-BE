using Dojo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dojo.Infrastructure.Persistence.Configurations;

internal sealed class BillingSettingsConfiguration : IEntityTypeConfiguration<BillingSettings>
{
    public void Configure(EntityTypeBuilder<BillingSettings> builder)
    {
        builder.ToTable("BillingSettings");
        builder.HasKey(b => b.Id);

        // One row per tenant.
        builder.HasIndex(b => b.TenantId)
            .IsUnique()
            .HasDatabaseName("IX_BillingSettings_TenantId");

        builder.Property(b => b.Currency).IsRequired().HasMaxLength(3);
        builder.Property(b => b.RegistrationFee).IsRequired().HasColumnType("decimal(18,3)");

        builder.Property(b => b.StatusId).IsRequired();
        builder.Property(b => b.CreatedOn).IsRequired();
        builder.Property(b => b.CreatedByEmail).IsRequired();
        builder.Property(b => b.CreatedByName).IsRequired();

        builder.HasMany(b => b.DiscountReasons)
            .WithOne(r => r.BillingSettings)
            .HasForeignKey(r => r.BillingSettingsId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(b => b.Branches)
            .WithOne(c => c.BillingSettings)
            .HasForeignKey(c => c.BillingSettingsId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class DiscountReasonConfiguration : IEntityTypeConfiguration<DiscountReason>
{
    public void Configure(EntityTypeBuilder<DiscountReason> builder)
    {
        builder.ToTable("DiscountReasons");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.Name).IsRequired().HasMaxLength(40);

        // Names are unique within the center, archived ones too.
        builder.HasIndex(r => new { r.TenantId, r.Name })
            .IsUnique()
            .HasDatabaseName("IX_DiscountReasons_TenantId_Name");

        builder.Property(r => r.DefaultType).HasConversion<short?>();
        builder.Property(r => r.DefaultValue).HasColumnType("decimal(18,3)");

        builder.Property(r => r.StatusId).IsRequired();
        builder.Property(r => r.CreatedOn).IsRequired();
        builder.Property(r => r.CreatedByEmail).IsRequired();
        builder.Property(r => r.CreatedByName).IsRequired();
    }
}

internal sealed class BranchBillingConfigConfiguration : IEntityTypeConfiguration<BranchBillingConfig>
{
    public void Configure(EntityTypeBuilder<BranchBillingConfig> builder)
    {
        builder.ToTable("BranchBillingConfigs");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.BranchId).IsRequired();

        builder.HasIndex(c => new { c.BillingSettingsId, c.BranchId })
            .IsUnique()
            .HasDatabaseName("IX_BranchBillingConfigs_Settings_Branch");

        builder.Property(c => c.InvoicePrefix).HasMaxLength(6);

        // Prefixes are unique in the center ("INV" is reserved and cannot be one).
        builder.HasIndex(c => new { c.TenantId, c.InvoicePrefix })
            .IsUnique()
            .HasDatabaseName("IX_BranchBillingConfigs_TenantId_InvoicePrefix")
            .HasFilter("\"InvoicePrefix\" IS NOT NULL");

        builder.Property(c => c.DefaultBusMonthlyFee).HasColumnType("decimal(18,3)");

        builder.Property(c => c.StatusId).IsRequired();
        builder.Property(c => c.CreatedOn).IsRequired();
        builder.Property(c => c.CreatedByEmail).IsRequired();
        builder.Property(c => c.CreatedByName).IsRequired();
    }
}

internal sealed class DocumentCounterConfiguration : IEntityTypeConfiguration<DocumentCounter>
{
    public void Configure(EntityTypeBuilder<DocumentCounter> builder)
    {
        builder.ToTable("DocumentCounters");
        builder.HasKey(c => c.Id);

        builder.Property(c => c.Key).IsRequired().HasMaxLength(100);

        builder.HasIndex(c => new { c.TenantId, c.Key })
            .IsUnique()
            .HasDatabaseName("IX_DocumentCounters_TenantId_Key");

        // Postgres' xmin system column as an optimistic-concurrency token: when two requests take the same
        // counter at once, the second SaveChanges fails and must retry, so a number never repeats or skips.
        builder.Property<uint>("xmin")
            .HasColumnName("xmin")
            .HasColumnType("xid")
            .ValueGeneratedOnAddOrUpdate()
            .IsConcurrencyToken();

        builder.Property(c => c.StatusId).IsRequired();
        builder.Property(c => c.CreatedOn).IsRequired();
        builder.Property(c => c.CreatedByEmail).IsRequired();
        builder.Property(c => c.CreatedByName).IsRequired();
    }
}

internal sealed class AuditLogEntryConfiguration : IEntityTypeConfiguration<AuditLogEntry>
{
    public void Configure(EntityTypeBuilder<AuditLogEntry> builder)
    {
        builder.ToTable("AuditLog");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.Action).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Entity).IsRequired().HasMaxLength(100);
        builder.Property(a => a.EntityId).IsRequired().HasMaxLength(100);
        builder.Property(a => a.Reason).HasMaxLength(500);
        builder.Property(a => a.BeforeJson).HasColumnType("jsonb");
        builder.Property(a => a.AfterJson).HasColumnType("jsonb");

        builder.HasIndex(a => new { a.TenantId, a.CreatedOn })
            .HasDatabaseName("IX_AuditLog_TenantId_CreatedOn");

        builder.Property(a => a.StatusId).IsRequired();
        builder.Property(a => a.CreatedOn).IsRequired();
        builder.Property(a => a.CreatedByEmail).IsRequired();
        builder.Property(a => a.CreatedByName).IsRequired();
    }
}
