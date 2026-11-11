using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by WebhooksController for refund.created / refund.updated / refund.failed; the refund is re-read for
// its status and OrderId / OrderLineId, whatever the event's name (D14, C1).
public sealed record SyncRefundStatusCommand(string RefundId) : ICommand;
