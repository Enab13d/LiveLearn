using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Entities;

namespace LiveLearn.Payment.Application.Commands;


internal sealed class StartPayoutOnboardingCommandHandler(
    IPayoutAccountRepository payoutAccountRepository,
    IPayeeOnboardingGateway payeeOnboardingGateway,
    ICurrentUser currentUser,
    IUnitOfWork unitOfWork) : ICommandHandler<StartPayoutOnboardingCommand, PayoutOnboardingLinkDto>
{
    public async Task<Result<PayoutOnboardingLinkDto>> Handle(StartPayoutOnboardingCommand request, CancellationToken ct)
    {
        var tutorId = currentUser.UserId;

        var payoutAccount = await payoutAccountRepository.GetByTutorIdAsync(tutorId, ct);
        if (payoutAccount is null)
        {
            // Idempotent per tutor at Stripe: a retry after a lost response or a failed commit gets the same
            // account back (D14). A concurrent start for the same tutor (rare) fails on the unique TutorId
            // index; the tutor's next click takes the branch above.
            var accountId = await payeeOnboardingGateway.CreateAccountAsync(tutorId, currentUser.Email, currentUser.Name, ct);
            if (!accountId.IsSuccess)
                return Result<PayoutOnboardingLinkDto>.Failure(accountId.Errors);

            payoutAccount = PayoutAccount.Create(tutorId, accountId.Value);
            await payoutAccountRepository.AddAsync(payoutAccount, ct);

            // Committed before the link is requested, so a failed link request doesn't lose the account.
            await unitOfWork.CommitAsync(ct);
        }

        // Every start issues a fresh link; an existing account resumes its onboarding (D3).
        var url = await payeeOnboardingGateway.CreateOnboardingLinkAsync(payoutAccount.StripeAccountId, ct);
        if (!url.IsSuccess)
            return Result<PayoutOnboardingLinkDto>.Failure(url.Errors);

        return new PayoutOnboardingLinkDto(url.Value);
    }
}
