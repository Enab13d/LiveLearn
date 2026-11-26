using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.Entities;


// One posting of a journal entry (D8). The amount is signed: debits positive, credits negative, so the
// lines of an entry sum to zero per currency.
public sealed class JournalLine : Entity<Guid>
{
    public Guid JournalEntryId { get; private set; }

    public string AccountCode { get; private set; } = null!;

    public Guid? TutorId { get; private set; }

    public Guid? OrderId { get; private set; }

    public Guid? OrderLineId { get; private set; }

    public Money Amount { get; private set; } = null!;

    private JournalLine() { }

    internal static JournalLine Create(Guid journalEntryId, LedgerAccount account, Money amount, Guid? orderId, Guid? orderLineId)
    {
        return new JournalLine()
        {
            Id = Guid.NewGuid(),
            JournalEntryId = journalEntryId,
            AccountCode = account.Code,
            TutorId = account.TutorId,
            OrderId = orderId,
            OrderLineId = orderLineId,
            Amount = amount,
        };
    }
}
