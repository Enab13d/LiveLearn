using LiveLearn.Certificate.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Certificate.Infrastructure.EntityConfigurations.Write;


internal sealed class CourseCertificateConfiguration : IEntityTypeConfiguration<CourseCertificate>
{
    public void Configure(EntityTypeBuilder<CourseCertificate> builder)
    {
        builder.ToTable("certificates");

        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.StudentName).IsRequired().HasMaxLength(128);

        builder.Property(e => e.CourseTitle).IsRequired().HasMaxLength(128);

        builder.Property(e => e.IssuedAt).IsRequired();

        builder.Property(e => e.StorageKey).IsRequired().HasMaxLength(256);

        // One certificate per course per student: a redelivered CourseCompletedEvent hits this key (business-key idempotency).
        builder.HasIndex(e => new { e.StudentId, e.CourseId }).IsUnique();
    }
}
