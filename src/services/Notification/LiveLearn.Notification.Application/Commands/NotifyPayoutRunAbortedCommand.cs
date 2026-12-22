using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyPayoutRunAbortedCommand(
    Guid PayoutRunId, string Period, decimal Required, decimal Available, string Currency) : ICommand;
