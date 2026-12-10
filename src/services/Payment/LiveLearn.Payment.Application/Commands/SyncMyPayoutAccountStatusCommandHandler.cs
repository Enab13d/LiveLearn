using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Errors;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;

namespace LiveLearn.Payment.Application.Commands;


internal sealed class SyncMyPayoutAccountStatusCommandHandler(
    ICurrentUser currentUser,
    IPayoutAccountRepository payoutAccountRepository,
    IPayeeOnboardingGateway payeeOnboardingGateway,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : ICommandHandler<SyncMyPayoutAccountStatusCommand>
{
    public async Task<Result> Handle(SyncMyPayoutAccountStatusCommand request, CancellationToken ct)
    {
        // Loaded before Stripe is read, like the webhook's sync: a concurrent sync with an older Stripe read
        // hits the xmin conflict instead of overwriting a newer status (D9).
        var payoutAccount = await payoutAccountRepository.GetByTutorIdAsync(currentUser.UserId, ct);
        if (payoutAccount is null)
            return Result.Failure(PayoutAccountErrors.NotStarted);

        var state = await payeeOnboardingGateway.GetAccountAsync(payoutAccount.StripeAccountId, ct);
        if (!state.IsSuccess)
            return Result.Failure(state.Errors);

        payoutAccount.UpdateStatus(state.Value.Status.ToDomain(), state.Value.DisplayLabel, timeProvider.GetUtcNow());

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
