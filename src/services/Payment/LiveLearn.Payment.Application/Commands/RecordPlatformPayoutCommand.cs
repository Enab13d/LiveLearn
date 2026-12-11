using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by WebhooksController for the platform's payout.paid / payout.failed; the payout is re-read for its
// status, amount and arrival, whatever the event's name (D8, D15).
public sealed record RecordPlatformPayoutCommand(string PayoutId) : ICommand;
