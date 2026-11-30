namespace LiveLearn.Ordering.Application.Repositories;


// The purchase saga's instances live in Infrastructure; Application only asks for the finished ones to go.
public interface IPurchaseSagaStore
{
    // Deletes Settled / Cancelled instances whose order was placed before placedBefore.
    Task DeleteFinishedAsync(DateTimeOffset placedBefore, CancellationToken ct);
}
