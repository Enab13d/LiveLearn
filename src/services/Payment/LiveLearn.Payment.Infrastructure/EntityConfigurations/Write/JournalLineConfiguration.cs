using LiveLearn.Payment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Write;


internal sealed class JournalLineConfiguration : IEntityTypeConfiguration<JournalLine>
{
    public void Configure(EntityTypeBuilder<JournalLine> builder)
    {
        builder.ToTable("journal_lines");

        // Ids are set by the domain; without this, lines of a new entry would be treated as existing rows.
        builder.Property(e => e.Id).ValueGeneratedNever();

        // Balances are sums of lines per account (D8).
        builder.Property(e => e.AccountCode).IsRequired().HasMaxLength(128);
        builder.HasIndex(e => e.AccountCode);

        // Tutor statements read a tutor's lines (D8).
        builder.HasIndex(e => e.TutorId);

        builder.ComplexProperty(e => e.Amount, money =>
        {
            money.Property(m => m.Amount).IsRequired().HasPrecision(19, 4);
            money.Property(m => m.Currency).IsRequired().HasMaxLength(3);
        });
    }
}
