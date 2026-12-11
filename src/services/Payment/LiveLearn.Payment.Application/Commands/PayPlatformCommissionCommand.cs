using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by PayPlatformCommissionConsumer once the completed run and its payout amount are committed (D4, D14).
public sealed record PayPlatformCommissionCommand(Guid PayoutRunId) : ICommand;
