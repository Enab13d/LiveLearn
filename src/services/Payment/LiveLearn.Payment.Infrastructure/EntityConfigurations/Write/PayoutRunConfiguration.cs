using LiveLearn.Payment.Domain.Common;
using LiveLearn.Payment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Write;


internal sealed class PayoutRunConfiguration : IEntityTypeConfiguration<PayoutRun>
{
    public void Configure(EntityTypeBuilder<PayoutRun> builder)
    {
        builder.ToTable("payout_runs");

        builder.Property(e => e.Id).ValueGeneratedNever();

        // Stored as "2027-01". Every stored value was written from a valid PayoutPeriod, so reading it back
        // can't fail.
        builder.Property(e => e.Period)
            .IsRequired()
            .HasMaxLength(7)
            .HasConversion(
                period => period.ToString(),
                value => PayoutPeriod.Create(int.Parse(value.Substring(0, 4)), int.Parse(value.Substring(5, 2))).Value);

        // One run per period: a job retry or a second instance that races past the handler's guard fails here (D11).
        builder.HasIndex(e => e.Period).IsUnique();

        builder.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(32);

        builder.Property(e => e.CreatedAt).IsRequired();

        // Version is bumped by every aggregate change, item-only ones included, so two transfers finishing
        // at once conflict; DbUpdateConcurrencyException propagates and the consumer retries on fresh state (D9).
        builder.Property(e => e.Version).IsRequired().IsConcurrencyToken();

        // Null until the run is Completed (D4).
        builder.ComplexProperty(e => e.PlatformPayoutAmount, money =>
        {
            money.Property(m => m.Amount).IsRequired().HasPrecision(19, 4);
            money.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });

        builder.HasMany(e => e.Items)
            .WithOne()
            .HasForeignKey(e => e.PayoutRunId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
