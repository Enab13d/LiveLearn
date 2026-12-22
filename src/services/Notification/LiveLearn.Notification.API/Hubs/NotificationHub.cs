using LiveLearn.BuildingBlocks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Notification.API.Hubs;


// Server-to-client only: NotificationReceived(notification). Missed pushes aren't replayed, so the client loads
// GET /api/notifications after (re)connecting.
[Authorize]
public sealed class NotificationHub : Hub
{
    public const string AdminsGroup = "admins";

    public static string UserGroup(Guid userId) => $"user:{userId}";

    // Groups are per connection and dropped when it closes, so joining on every connect is all it takes.
    public override async Task OnConnectedAsync()
    {
        var userId = Context.User?.GetUserId();
        if (userId is null)
        {
            Context.Abort();
            return;
        }

        await Groups.AddToGroupAsync(Context.ConnectionId, UserGroup(userId.Value), Context.ConnectionAborted);

        if (Context.User!.IsInRole("Admin"))
            await Groups.AddToGroupAsync(Context.ConnectionId, AdminsGroup, Context.ConnectionAborted);

        await base.OnConnectedAsync();
    }
}
