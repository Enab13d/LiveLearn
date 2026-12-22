using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Dto;

namespace LiveLearn.Notification.Application.Queries;

// The caller's notifications, newest first.
public sealed record GetNotificationsQuery(int PageNumber, int PageSize) : IQuery<UserNotificationsDto>;
