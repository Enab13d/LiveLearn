using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Infrastructure.Contexts;

namespace LiveLearn.Payment.Infrastructure.Repositories;


// A duplicate SourceRef violates the unique index and propagates like any other save failure (D9).
internal sealed class JournalEntryRepository(WriteDbContext dbContext) : IJournalEntryRepository
{
    public async Task AddAsync(JournalEntry entry, CancellationToken ct = default)
    {
        await dbContext.JournalEntries.AddAsync(entry, ct);
    }
}
