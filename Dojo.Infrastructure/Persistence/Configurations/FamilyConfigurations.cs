using Dojo.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Dojo.Infrastructure.Persistence.Configurations;

internal sealed class FamilyConfiguration : IEntityTypeConfiguration<Family>
{
    public void Configure(EntityTypeBuilder<Family> builder)
    {
        builder.ToTable("Families");
        builder.HasKey(f => f.Id);

        builder.Property(f => f.BranchId).IsRequired();
        builder.Property(f => f.Name).IsRequired().HasMaxLength(200);
        builder.Property(f => f.Address).HasMaxLength(500);
        builder.Property(f => f.Notes).HasMaxLength(1000);

        builder.HasIndex(f => new { f.TenantId, f.BranchId, f.Name })
            .HasDatabaseName("IX_Families_TenantId_BranchId_Name");

        builder.HasMany(f => f.Guardians)
            .WithOne(g => g.Family)
            .HasForeignKey(g => g.FamilyId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.Property(f => f.StatusId).IsRequired();
        builder.Property(f => f.CreatedOn).IsRequired();
        builder.Property(f => f.CreatedByEmail).IsRequired();
        builder.Property(f => f.CreatedByName).IsRequired();
    }
}

internal sealed class FamilyGuardianConfiguration : IEntityTypeConfiguration<FamilyGuardian>
{
    public void Configure(EntityTypeBuilder<FamilyGuardian> builder)
    {
        builder.ToTable("FamilyGuardians");
        builder.HasKey(g => g.Id);

        builder.Property(g => g.BranchId).IsRequired();
        builder.Property(g => g.Name).IsRequired().HasMaxLength(150);
        builder.Property(g => g.Relation).IsRequired().HasConversion<short>();
        builder.Property(g => g.Phone).IsRequired().HasMaxLength(20);
        builder.Property(g => g.Email).HasMaxLength(150);

        // The lookup staff use first: "find the family by phone".
        builder.HasIndex(g => new { g.TenantId, g.BranchId, g.Phone })
            .HasDatabaseName("IX_FamilyGuardians_TenantId_BranchId_Phone");

        builder.Property(g => g.StatusId).IsRequired();
        builder.Property(g => g.CreatedOn).IsRequired();
        builder.Property(g => g.CreatedByEmail).IsRequired();
        builder.Property(g => g.CreatedByName).IsRequired();
    }
}

internal sealed class StudentRankHistoryConfiguration : IEntityTypeConfiguration<StudentRankHistory>
{
    public void Configure(EntityTypeBuilder<StudentRankHistory> builder)
    {
        builder.ToTable("StudentRankHistory");
        builder.HasKey(r => r.Id);

        builder.Property(r => r.BranchId).IsRequired();
        builder.Property(r => r.Rank).IsRequired().HasConversion<short>();
        builder.Property(r => r.Source).IsRequired().HasConversion<short>();
        builder.Property(r => r.Note).HasMaxLength(500);

        builder.HasOne(r => r.Student)
            .WithMany()
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(r => new { r.StudentId, r.Date })
            .HasDatabaseName("IX_StudentRankHistory_StudentId_Date");

        builder.Property(r => r.StatusId).IsRequired();
        builder.Property(r => r.CreatedOn).IsRequired();
        builder.Property(r => r.CreatedByEmail).IsRequired();
        builder.Property(r => r.CreatedByName).IsRequired();
    }
}
