using LiveLearn.Payment.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Payment.Infrastructure.EntityConfigurations.Write;


// Append-only (D8): entries are inserted, never updated, so there is no concurrency token.
internal sealed class JournalEntryConfiguration : IEntityTypeConfiguration<JournalEntry>
{
    public void Configure(EntityTypeBuilder<JournalEntry> builder)
    {
        builder.ToTable("journal_entries");

        builder.Property(e => e.Id).ValueGeneratedNever();

        builder.Property(e => e.Type).IsRequired().HasConversion<string>().HasMaxLength(32);

        builder.Property(e => e.OccurredAt).IsRequired();

        // One entry per business event: recording the same event twice fails here (D8).
        builder.Property(e => e.SourceRef).IsRequired().HasMaxLength(128);
        builder.HasIndex(e => e.SourceRef).IsUnique();

        builder.HasMany(e => e.Lines)
            .WithOne()
            .HasForeignKey(e => e.JournalEntryId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
