using LiveLearn.BuildingBlocks;

namespace LiveLearn.Notification.Application.Commands;

public sealed record NotifyOrderCancelledCommand(Guid OrderId, Guid StudentId) : ICommand;
