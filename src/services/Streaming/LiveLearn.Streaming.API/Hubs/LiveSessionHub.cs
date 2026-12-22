using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Commands;
using LiveLearn.Streaming.Application.Dto;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Streaming.API.Hubs;


// Client-to-server: JoinSession, LeaveSession, SendMessage. Server-to-client: MessageReceived(sessionId, message),
// ViewerCountUpdated(sessionId, count) every few seconds, SessionEnded(sessionId).
[Authorize]
public sealed class LiveSessionHub(ISender mediator, LiveViewerRegistry registry) : Hub
{
    // Keycloak's display name; the username stands in when the profile scope wasn't requested.
    private const string NameClaim = "name";
    private const string UsernameClaim = "preferred_username";

    public static string GroupName(Guid sessionId) => $"live-session:{sessionId}";

    // The ticket comes from Catalog's live watch-ticket endpoint. Returns the latest chat messages, oldest first.
    // The connection joins the group before the history is read, so a message or end in between still reaches it
    // (the client may get a message both ways); it is removed again if the join is refused.
    public async Task<IReadOnlyList<ChatMessageDto>> JoinSession(Guid sessionId, string watchTicket)
    {
        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(sessionId), Context.ConnectionAborted);

        var userId = Context.User?.GetUserId() ?? Guid.Empty;
        var result = await mediator.Send(new JoinLiveSessionCommand(sessionId, watchTicket, userId), Context.ConnectionAborted);

        if (!result.IsSuccess)
        {
            await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(sessionId), CancellationToken.None);
            throw new HubException(result.FirstError.Message);
        }

        registry.Join(Context.ConnectionId, sessionId);

        return result.Value;
    }

    public async Task LeaveSession(Guid sessionId)
    {
        registry.Leave(Context.ConnectionId, sessionId);
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, GroupName(sessionId), Context.ConnectionAborted);
    }

    // Only for a joined session, whose ticket was checked on join. The message comes back through MessageReceived.
    public async Task SendMessage(Guid sessionId, string content)
    {
        if (!registry.HasJoined(Context.ConnectionId, sessionId))
            throw new HubException("Join the live session before sending messages");

        var senderId = Context.User?.GetUserId() ?? Guid.Empty;
        var senderName = Context.User?.FindFirst(NameClaim)?.Value ?? Context.User?.FindFirst(UsernameClaim)?.Value ?? string.Empty;
        var result = await mediator.Send(new PostChatMessageCommand(sessionId, senderId, senderName, content), Context.ConnectionAborted);

        if (!result.IsSuccess)
            throw new HubException(result.FirstError.Message);
    }

    // SignalR drops the connection from its groups itself.
    public override Task OnDisconnectedAsync(Exception? exception)
    {
        registry.RemoveConnection(Context.ConnectionId);
        return base.OnDisconnectedAsync(exception);
    }
}
