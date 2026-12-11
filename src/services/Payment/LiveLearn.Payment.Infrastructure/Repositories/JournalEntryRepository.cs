using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Domain.Entities;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Repositories;


// A duplicate SourceRef violates the unique index and propagates like any other save failure (D9).
internal sealed class JournalEntryRepository(WriteDbContext dbContext) : IJournalEntryRepository
{
    public async Task AddAsync(JournalEntry entry, CancellationToken ct = default)
    {
        await dbContext.JournalEntries.AddAsync(entry, ct);
    }

    public async Task<bool> ExistsAsync(string sourceRef, CancellationToken ct = default)
    {
        return await dbContext.JournalEntries.AnyAsync(e => e.SourceRef == sourceRef, ct);
    }
}
