using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.Repositories;


// Append-only (D8): entries are added, never loaded for change, updated or deleted, so this doesn't
// extend IRepository. Balances and statements are read through ReadDbContext.
public interface IJournalEntryRepository
{
    Task AddAsync(JournalEntry entry, CancellationToken ct = default);
}
