using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Services;


// Tutor connected accounts and their hosted onboarding at the PSP (D2, D3, D9). No PSP types cross this port.
public interface IPayeeOnboardingGateway
{
    // Creates the recipient account once per tutor: TutorId is the idempotency key, so a retry with the same
    // request returns the same account, and it is stored on the account so support can find a stray one after
    // the key expired. A permanent rejection is a failure; transient errors throw so the caller's retry
    // runs again (D14). An idempotency conflict (a parallel request with the same key still running) is
    // transient too; the key reused with different parameters (changed email / name claims) is a failure.
    // A null email / name is left out; the hosted onboarding collects it. Returns the account id.
    Task<Result<string>> CreateAccountAsync(Guid tutorId, string? email, string? displayName, CancellationToken ct);

    // A fresh single-use, short-lived onboarding URL; never stored or emailed (D3). An account that doesn't
    // exist is a failure.
    Task<Result<string>> CreateOnboardingLinkAsync(string accountId, CancellationToken ct);

    // Re-reads the account and maps it to a payout status (D3); the mapping lives in the adapter. An account
    // that doesn't exist is a failure.
    Task<Result<PayeeAccountState>> GetAccountAsync(string accountId, CancellationToken ct);
}
