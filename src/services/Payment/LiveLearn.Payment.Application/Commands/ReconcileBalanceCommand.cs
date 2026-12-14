using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by the daily reconciliation job; matches the ledger's PspClearing against the Stripe balance (D8).
public sealed record ReconcileBalanceCommand : ICommand;
