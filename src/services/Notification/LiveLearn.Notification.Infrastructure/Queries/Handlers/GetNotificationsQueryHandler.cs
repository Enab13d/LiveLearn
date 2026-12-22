using LiveLearn.BuildingBlocks;
using LiveLearn.Notification.Application.Dto;
using LiveLearn.Notification.Application.Queries;
using LiveLearn.Notification.Application.Services;
using LiveLearn.Notification.Domain.Entities;
using LiveLearn.Notification.Infrastructure.Persistence;
using MongoDB.Driver;

namespace LiveLearn.Notification.Infrastructure.Queries.Handlers;


internal sealed class GetNotificationsQueryHandler(ICurrentUser currentUser, IMongoCollection<UserNotification> collection)
    : IQueryHandler<GetNotificationsQuery, UserNotificationsDto>
{
    public async Task<Result<UserNotificationsDto>> Handle(GetNotificationsQuery request, CancellationToken ct)
    {
        var visible = UserNotificationFilters.VisibleTo(currentUser.UserId, currentUser.IsAdmin);
        var unread = visible & Builders<UserNotification>.Filter.Eq(n => n.IsRead, false);

        var totalCount = await collection.CountDocumentsAsync(visible, cancellationToken: ct);
        var unreadCount = await collection.CountDocumentsAsync(unread, cancellationToken: ct);

        var notifications = await collection.Find(visible)
            .SortByDescending(n => n.CreatedAt)
            .ThenBy(n => n.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Limit(request.PageSize)
            .Project(n => new UserNotificationDto(n.Id, n.Type, n.Title, n.Body, n.ActionUrl, n.IsRead, n.CreatedAt))
            .ToListAsync(ct);

        var page = new PagedResult<UserNotificationDto>(notifications, (int)totalCount, request.PageNumber, request.PageSize);

        return new UserNotificationsDto(page, unreadCount);
    }
}
