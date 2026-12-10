using LiveLearn.Payment.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Read;


internal sealed class PayoutAccountReadModelConfiguration : IEntityTypeConfiguration<PayoutAccountReadModel>
{
    public void Configure(EntityTypeBuilder<PayoutAccountReadModel> builder)
    {
        builder.ToTable("payout_accounts");
        builder.HasKey(e => e.Id);
    }
}
