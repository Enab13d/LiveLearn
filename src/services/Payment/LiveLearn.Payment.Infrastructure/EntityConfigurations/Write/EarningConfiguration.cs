using LiveLearn.Payment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Write;


internal sealed class EarningConfiguration : IEntityTypeConfiguration<Earning>
{
    public void Configure(EntityTypeBuilder<Earning> builder)
    {
        builder.ToTable("earnings");

        builder.Property(e => e.Id).ValueGeneratedNever();

        // One earning per order line: a sale recorded twice fails here instead of paying the tutor twice (D13).
        builder.HasIndex(e => e.OrderLineId).IsUnique();

        builder.HasIndex(e => e.TutorId);

        // The daily release looks up Pending earnings whose window has closed (D14).
        builder.HasIndex(e => new { e.Status, e.RefundWindowEndsAt });

        // A transfer's outcome looks up the earnings allocated to its payout run item (D11).
        builder.HasIndex(e => e.PayoutRunItemId);

        builder.ComplexProperty(e => e.Amount, money =>
        {
            money.Property(m => m.Amount).IsRequired().HasPrecision(19, 4);
            money.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });

        builder.Property(e => e.TutorShareRate).IsRequired().HasPrecision(5, 4);

        builder.Property(e => e.RefundWindowEndsAt).IsRequired();

        builder.Property(e => e.Status).IsRequired().HasConversion<string>().HasMaxLength(32);

        // xmin: a refund event and the release changing the same earning conflict instead of overwriting
        // each other; the entry point retries on fresh state (D9).
        builder.Property<uint>("Version").IsRowVersion();
    }
}
