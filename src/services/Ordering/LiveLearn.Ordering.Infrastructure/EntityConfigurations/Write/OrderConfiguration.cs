using LiveLearn.Ordering.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Ordering.Infrastructure.EntityConfigurations.Write;


internal sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.ToTable("orders");

        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.PlacedAt).IsRequired();

        builder.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(16);

        builder.Property(e => e.Total).IsRequired().HasPrecision(19, 4);

        builder.HasIndex(e => e.StudentId);

        // Version is bumped by every aggregate change, line-only ones included, so concurrent saga steps and
        // refund consumers on the same order conflict; the consumer retry re-applies on fresh state.
        builder.Property(e => e.Version).IsRequired().IsConcurrencyToken();

        builder.HasMany(e => e.Lines)
            .WithOne()
            .HasForeignKey(e => e.OrderId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
