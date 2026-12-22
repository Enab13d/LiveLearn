using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyTransferCompletedCommand(
    Guid PayoutRunId, Guid TutorId, string Period, decimal Amount, string Currency) : ICommand;
