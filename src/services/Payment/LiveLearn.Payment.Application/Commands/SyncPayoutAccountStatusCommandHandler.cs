using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Errors;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;

namespace LiveLearn.Payment.Application.Commands;


internal sealed class SyncPayoutAccountStatusCommandHandler(
    IPayoutAccountRepository payoutAccountRepository,
    IPayeeOnboardingGateway payeeOnboardingGateway,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SyncPayoutAccountStatusCommand>
{
    public async Task<Result> Handle(SyncPayoutAccountStatusCommand request, CancellationToken ct)
    {
        // Loaded before Stripe is read: of two concurrent syncs, the second to commit hits the xmin conflict, so
        // an older Stripe read can't silently overwrite a newer one; the redelivery re-reads Stripe (D9).
        var payoutAccount = await payoutAccountRepository.GetByStripeAccountIdAsync(request.StripeAccountId, ct);
        if (payoutAccount is null)
            return Result.Failure(PayoutAccountErrors.NotFound(request.StripeAccountId));

        var state = await payeeOnboardingGateway.GetAccountAsync(request.StripeAccountId, ct);
        if (!state.IsSuccess)
            return Result.Failure(state.Errors);

        // A repeated sync changes nothing and raises no event; the domain event handler publishes a change.
        payoutAccount.UpdateStatus(state.Value.Status.ToDomain(), state.Value.DisplayLabel, timeProvider.GetUtcNow());

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
