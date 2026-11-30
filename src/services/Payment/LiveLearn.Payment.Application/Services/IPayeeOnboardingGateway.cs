using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Services;


// Tutor connected accounts and their hosted onboarding at the PSP (D2, D3, D9). No PSP types cross this port.
public interface IPayeeOnboardingGateway
{
    // Creates the recipient account once per idempotency key (TutorId); a retry with the same request returns
    // the same account. A permanent rejection is a failure; transient errors throw so the caller's retry
    // runs again (D14). An idempotency conflict (a parallel request with the same key still running) is
    // transient too; the key reused with different parameters (changed email / name claims) is a failure.
    // Returns the account id.
    Task<Result<string>> CreateAccountAsync(string email, string displayName, string idempotencyKey, CancellationToken ct);

    // A fresh single-use, short-lived onboarding URL; never stored or emailed (D3). An account that doesn't
    // exist is a failure.
    Task<Result<string>> CreateOnboardingLinkAsync(string accountId, CancellationToken ct);

    // Re-reads the account and maps it to a payout status (D3); the mapping lives in the adapter. An account
    // that doesn't exist is a failure.
    Task<Result<PayeeAccountState>> GetAccountAsync(string accountId, CancellationToken ct);
}
