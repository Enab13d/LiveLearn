using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent for the thin account events; the account is re-read, whatever the event says (D3, D14, D15).
public sealed record SyncPayoutAccountStatusCommand(string StripeAccountId) : ICommand;
