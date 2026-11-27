using LiveLearn.Payment.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Read;


internal sealed class JournalLineReadModelConfiguration : IEntityTypeConfiguration<JournalLineReadModel>
{
    public void Configure(EntityTypeBuilder<JournalLineReadModel> builder)
    {
        builder.ToTable("journal_lines");
        builder.HasKey(e => e.Id);

        // The write model stores Money as a complex property: <Property>_Amount / <Property>_Currency.
        builder.Property(e => e.Amount).HasColumnName("Amount_Amount");
        builder.Property(e => e.Currency).HasColumnName("Amount_Currency");
    }
}
