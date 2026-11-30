namespace LiveLearn.Payment.Application.Services;


// DisplayLabel is e.g. "Bank •••• 6789", null until a payout method is on file.
public sealed record PayeeAccountState(PayeeAccountStatus Status, string? DisplayLabel);

// The D3 mapping of a PSP account. No NotStarted: every existing account maps to one of these, and
// PendingVerification comes first so an unset value is D3's "otherwise" case, never a frozen account.
public enum PayeeAccountStatus
{
    PendingVerification,
    Ready,
    Restricted
}
