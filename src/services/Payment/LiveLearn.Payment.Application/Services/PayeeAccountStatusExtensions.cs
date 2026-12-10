using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Application.Services;


internal static class PayeeAccountStatusExtensions
{
    public static PayoutAccountStatus ToDomain(this PayeeAccountStatus status) => status switch
    {
        PayeeAccountStatus.PendingVerification => PayoutAccountStatus.PendingVerification,
        PayeeAccountStatus.Ready => PayoutAccountStatus.Ready,
        PayeeAccountStatus.Restricted => PayoutAccountStatus.Restricted,
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unmapped payee account status"),
    };
}
