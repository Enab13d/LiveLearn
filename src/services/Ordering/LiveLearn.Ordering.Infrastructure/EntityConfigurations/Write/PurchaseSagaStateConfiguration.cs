using LiveLearn.Ordering.Infrastructure.Sagas;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Ordering.Infrastructure.EntityConfigurations.Write;


internal sealed class PurchaseSagaStateConfiguration : IEntityTypeConfiguration<PurchaseSagaState>
{
    public void Configure(EntityTypeBuilder<PurchaseSagaState> builder)
    {
        builder.ToTable("purchase_saga_states");

        builder.HasKey(e => e.CorrelationId);
        builder.Property(e => e.CorrelationId).ValueGeneratedNever();

        builder.Property(e => e.CurrentState).IsRequired().HasMaxLength(64);

        builder.Property(e => e.PaymentTimeoutTokenId).IsRequired(false);

        // Optimistic concurrency for the EF saga repository (O8).
        builder.Property(e => e.Version).IsRowVersion();
    }
}
