using LiveLearn.Catalog.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using NpgsqlTypes;

namespace LiveLearn.Catalog.Infrastructure.EntityConfigurations.Write;


internal sealed class CourseConfiguration : IEntityTypeConfiguration<Course>
{
    public void Configure(EntityTypeBuilder<Course> builder)
    {
        builder.ToTable("courses");
        builder.Property(e => e.Title).IsRequired().HasMaxLength(128);
        builder.Property(e => e.Description).IsRequired().HasMaxLength(2048);
        builder.Property(e => e.ThumbnailUrl).IsRequired(false).HasMaxLength(2048);
        builder.Property(e => e.Price).HasPrecision(18, 2);
        // Update decides on the price / title events by Status, so a Publish or Archive committed meanwhile must
        // conflict with it — otherwise a draft price change lands after the published snapshot with no event.
        builder.Property(e => e.Status).HasConversion<string>().IsConcurrencyToken();
        // Every structural change bumps Revision, so two concurrent ones conflict instead of sharing a revision.
        builder.Property(e => e.Revision).IsConcurrencyToken();
        // Every price change bumps PriceVersion, so two concurrent ones conflict instead of sharing a version.
        builder.Property(e => e.PriceVersion).IsConcurrencyToken();
        builder.HasMany(e => e.Sections).WithOne().HasForeignKey(e => e.CourseId);

        builder.HasOne<Category>().WithMany().HasForeignKey(e => e.CategoryId);

        builder.Property<NpgsqlTsVector>("SearchVector")
                .IsGeneratedTsVectorColumn("english", "Title", "Description");

        builder.HasIndex("SearchVector").HasMethod("GIN");

    }

}


