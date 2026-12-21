using LiveLearn.Enrollment.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Enrollment.Infrastructure.EntityConfigurations.Write;


internal sealed class CourseRevisionConfiguration : IEntityTypeConfiguration<CourseRevision>
{
    public void Configure(EntityTypeBuilder<CourseRevision> builder)
    {
        builder.ToTable("course_revisions");

        builder.HasKey(e => e.CourseId);
        builder.Property(e => e.Revision).IsRequired().IsConcurrencyToken();
        builder.Property(e => e.OwnerId).IsRequired();
        builder.Property(e => e.Price).IsRequired(false).HasPrecision(19, 4);
        builder.Property(e => e.PriceVersion).IsRequired(false);
        builder.Property(e => e.IsArchived).IsRequired();
    }
}
