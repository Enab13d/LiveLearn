using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by ExecuteTransferConsumer once the payout run is committed (D14).
public sealed record ExecuteTransferCommand(Guid PayoutRunItemId) : ICommand;
