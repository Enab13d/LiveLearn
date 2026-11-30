using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Repositories;

namespace LiveLearn.Ordering.Application.Commands;


// The saga state has no timestamp, so age comes from the order's PlacedAt (O8). A rerun deletes only what is
// still there, so a missed or repeated run is harmless.
internal sealed class DeleteFinishedPurchaseSagasCommandHandler(
    IPurchaseSagaStore purchaseSagaStore,
    TimeProvider timeProvider) : ICommandHandler<DeleteFinishedPurchaseSagasCommand>
{
    private static readonly TimeSpan Retention = TimeSpan.FromDays(7);

    public async Task<Result> Handle(DeleteFinishedPurchaseSagasCommand request, CancellationToken ct)
    {
        await purchaseSagaStore.DeleteFinishedAsync(timeProvider.GetUtcNow() - Retention, ct);

        return Result.Success();
    }
}
