using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Commands;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Streaming.API.Hubs;


// Server-to-client only: Progress(videoId, percent), then Ready(videoId) or Failed(videoId).
[Authorize]
public sealed class VideoProgressHub(ISender mediator) : Hub
{
    public static string GroupName(Guid videoId) => $"video:{videoId}";

    // The ticket comes from Catalog's progress-ticket endpoint. Earlier updates aren't replayed, so the client reads
    // the video's status after joining.
    public async Task JoinVideo(Guid videoId, string ticket)
    {
        var userId = Context.User?.GetUserId() ?? Guid.Empty;
        var result = await mediator.Send(new JoinVideoProgressCommand(videoId, ticket, userId), Context.ConnectionAborted);

        if (!result.IsSuccess)
            throw new HubException(result.FirstError.Message);

        await Groups.AddToGroupAsync(Context.ConnectionId, GroupName(videoId), Context.ConnectionAborted);
    }
}
