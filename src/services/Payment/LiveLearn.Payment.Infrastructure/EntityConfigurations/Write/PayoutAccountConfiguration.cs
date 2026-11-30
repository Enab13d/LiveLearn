using LiveLearn.Payment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Write;


internal sealed class PayoutAccountConfiguration : IEntityTypeConfiguration<PayoutAccount>
{
    public void Configure(EntityTypeBuilder<PayoutAccount> builder)
    {
        builder.ToTable("payout_accounts");

        builder.Property(e => e.Id).ValueGeneratedNever();

        // One account per tutor: two parallel "Set up payouts" requests that race past the handler's guard
        // fail here instead of linking a second Stripe account (D3).
        builder.HasIndex(e => e.TutorId).IsUnique();

        // Account events are looked up by the Stripe ID (D15).
        builder.HasIndex(e => e.StripeAccountId).IsUnique();

        builder.Property(e => e.StripeAccountId).IsRequired().HasMaxLength(255);

        builder.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(32);

        builder.Property(e => e.DisplayLabel).HasMaxLength(128);

        // xmin: two account events syncing the same account at once conflict instead of the slower one
        // writing an older Stripe read; the webhook redelivery re-reads Stripe (D9).
        builder.Property<uint>("Version").IsRowVersion();
    }
}
