using Dojo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dojo.Infrastructure.Persistence.Configurations;

internal sealed class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> builder)
    {
        builder.ToTable("Students");
        builder.HasKey(s => s.Id);

        builder.Property(s => s.BranchId).IsRequired();

        // ── Identity ────────────────────────────────────────────────
        builder.Property(s => s.FirstName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(s => s.LastName)
            .IsRequired()
            .HasMaxLength(150);

        builder.Property(s => s.Email)
            .HasMaxLength(150);   // nullable — no IsRequired()

        builder.HasIndex(s => new { s.TenantId, s.Email })
            .IsUnique()
            .HasDatabaseName("IX_Students_TenantId_Email")
            .HasFilter("\"Email\" IS NOT NULL");   // allow multiple NULLs

        builder.Property(s => s.PhoneNumber)
            .IsRequired()
            .HasMaxLength(50);

        // ── Demographics ─────────────────────────────────────────────
        builder.Property(s => s.DateOfBirth).IsRequired();

        builder.Property(s => s.Gender)
            .IsRequired()
            .HasConversion<short>();

        // ── Membership ───────────────────────────────────────────────
        builder.Property(s => s.StartDate).IsRequired();

        // EndDate (the end of the latest subscription) and SubscriptionPlanId stay null until the first
        // subscription is sold at checkout: a student can be registered before any plan is chosen.
        builder.Property(s => s.EndDate);

        builder.Property(s => s.JoinedOn);

        builder.Property(s => s.BeltLevel)
            .IsRequired()
            .HasConversion<short>();

        builder.Property(s => s.SubscriptionPlanId);

        builder.Property(s => s.FreezeReason).HasConversion<short?>();
        builder.Property(s => s.FreezeNote).HasMaxLength(300);
        builder.Property(s => s.WeightKg).HasColumnType("decimal(5,2)");
        builder.Property(s => s.HeightCm).HasColumnType("decimal(5,1)");

        builder.HasOne(s => s.SubscriptionPlan)
            .WithMany(p => p.Students)
            .HasForeignKey(s => s.SubscriptionPlanId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);   // archiving a plan must not cascade-delete students

        // ── Family and number ────────────────────────────────────────
        builder.HasOne(s => s.Family)
            .WithMany(f => f.Students)
            .HasForeignKey(s => s.FamilyId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => s.FamilyId)
            .HasDatabaseName("IX_Students_FamilyId");

        builder.HasIndex(s => new { s.TenantId, s.StudentNumber })
            .IsUnique()
            .HasDatabaseName("IX_Students_TenantId_StudentNumber")
            .HasFilter("\"StudentNumber\" IS NOT NULL");

        builder.Property(s => s.NameAr).HasMaxLength(200);

        // ── Summary of the latest subscription ───────────────────────
        builder.Property(s => s.CurrentPlanName).HasMaxLength(200);
        builder.Property(s => s.HasBalanceDue).HasDefaultValue(false);

        // ── Health and safety ────────────────────────────────────────
        builder.Property(s => s.MedicalConditions).HasMaxLength(1000);
        builder.Property(s => s.Allergies).HasMaxLength(1000);
        builder.Property(s => s.Medications).HasMaxLength(1000);
        builder.Property(s => s.Injuries).HasMaxLength(1000);
        builder.Property(s => s.BloodType).HasMaxLength(10);

        // ── Taekwondo ────────────────────────────────────────────────
        builder.Property(s => s.FederationId).HasMaxLength(50);
        builder.Property(s => s.UniformSize).HasMaxLength(20);
        builder.Property(s => s.Notes).HasMaxLength(1000);

        // ── Left the center ──────────────────────────────────────────
        builder.Property(s => s.LeftReason).HasConversion<short?>();
        builder.Property(s => s.LeftNote).HasMaxLength(500);

        // Class ↔ Student relationship (one class has many students) is configured on the
        // Class side in ClassConfiguration; this index just speeds up roster lookups by class.
        builder.HasIndex(s => s.ClassId)
            .HasDatabaseName("IX_Students_ClassId");

        // ── Snapshot ─────────────────────────────────────────────────
        builder.Property(s => s.Price)
            .IsRequired()
            .HasColumnType("decimal(18,3)");

        builder.Property(s => s.Currency)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(s => s.DurationMonths).IsRequired();

        // ── Optional ─────────────────────────────────────────────────
        builder.Property(s => s.ProfileImageUrl).HasMaxLength(500);  // Cloudflare Images URL
        builder.Property(s => s.EmergencyContact).HasMaxLength(200);

        // ── Freeze audit ─────────────────────────────────────────────
        builder.Property(s => s.FrozenByEmail).HasMaxLength(150);
        builder.Property(s => s.FrozenByName).HasMaxLength(150);

        // ── Computed ─────────────────────────────────────────────────
        builder.Ignore(s => s.FullName);

        // ── Audit ────────────────────────────────────────────────────
        builder.Property(s => s.StatusId).IsRequired();
        builder.Property(s => s.CreatedOn).IsRequired();
        builder.Property(s => s.CreatedByEmail).IsRequired();
        builder.Property(s => s.CreatedByName).IsRequired();
    }
}
