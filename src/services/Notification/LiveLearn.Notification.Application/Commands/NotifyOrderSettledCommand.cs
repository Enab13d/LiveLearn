using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyOrderSettledCommand(Guid OrderId, Guid StudentId) : ICommand;
