using LiveLearn.Certificate.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Certificate.Infrastructure.EntityConfigurations.Write;


internal sealed class UserProjectionConfiguration : IEntityTypeConfiguration<UserProjection>
{
    public void Configure(EntityTypeBuilder<UserProjection> builder)
    {
        builder.ToTable("user_projections");

        builder.HasKey(e => e.UserId);
        builder.Property(e => e.UserId).ValueGeneratedNever();
        // Identity's name limits
        builder.Property(e => e.FirstName).IsRequired().HasMaxLength(32);
        builder.Property(e => e.LastName).IsRequired().HasMaxLength(32);
        builder.Property(e => e.UpdatedAt).IsRequired();

        // xmin: concurrent applies to the same user conflict instead of overwriting each other; the consumer
        // retry re-applies on fresh state.
        builder.Property<uint>("Version").IsRowVersion();
    }
}
