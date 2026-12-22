using LiveLearn.Certificate.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Certificate.Infrastructure.EntityConfigurations.Write;


internal sealed class CourseProjectionConfiguration : IEntityTypeConfiguration<CourseProjection>
{
    public void Configure(EntityTypeBuilder<CourseProjection> builder)
    {
        builder.ToTable("course_projections");

        builder.HasKey(e => e.CourseId);
        builder.Property(e => e.CourseId).ValueGeneratedNever();
        // Catalog's course title limit
        builder.Property(e => e.Title).IsRequired().HasMaxLength(128);
        builder.Property(e => e.TitleUpdatedAt).IsRequired();

        // xmin: CoursePublishedEvent and CourseTitleChangedEvent for one course conflict instead of overwriting
        // each other; the consumer retry re-applies on fresh state.
        builder.Property<uint>("Version").IsRowVersion();
    }
}
