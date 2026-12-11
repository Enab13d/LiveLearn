using LiveLearn.Payment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Write;


internal sealed class PayoutRunItemConfiguration : IEntityTypeConfiguration<PayoutRunItem>
{
    public void Configure(EntityTypeBuilder<PayoutRunItem> builder)
    {
        builder.ToTable("payout_run_items");

        // Ids are set by the domain; without this, items of a tracked run would be treated as existing rows.
        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.ComplexProperty(e => e.Amount, money =>
        {
            money.Property(m => m.Amount).IsRequired().HasPrecision(19, 4);
            money.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });

        // A uuid[] column: the lines are only read with their item, never queried on their own.
        builder.PrimitiveCollection(e => e.OrderLineIds).IsRequired();

        builder.Property(e => e.StripeTransferId).HasMaxLength(255);

        builder.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(32);
    }
}
