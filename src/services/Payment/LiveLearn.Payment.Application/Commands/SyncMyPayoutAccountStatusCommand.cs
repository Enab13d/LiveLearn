using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by the SPA's return page; the tutor is the caller (sub), the Stripe account comes from their row (D3).
public sealed record SyncMyPayoutAccountStatusCommand : ICommand;
