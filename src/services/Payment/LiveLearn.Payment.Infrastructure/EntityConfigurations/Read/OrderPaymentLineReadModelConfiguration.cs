using LiveLearn.Payment.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Read;


internal sealed class OrderPaymentLineReadModelConfiguration : IEntityTypeConfiguration<OrderPaymentLineReadModel>
{
    public void Configure(EntityTypeBuilder<OrderPaymentLineReadModel> builder)
    {
        builder.ToTable("order_payment_lines");
        builder.HasKey(e => e.Id);
    }
}
