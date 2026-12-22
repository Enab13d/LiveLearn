using LiveLearn.Streaming.API.Hubs;
using LiveLearn.Streaming.Application.Dto;
using LiveLearn.Streaming.Application.Services;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Streaming.API.Services;


internal sealed class SignalRLiveSessionNotifier(IHubContext<LiveSessionHub> hubContext, LiveViewerRegistry registry) : ILiveSessionNotifier
{
    public Task MessageReceivedAsync(Guid sessionId, ChatMessageDto message, CancellationToken ct) =>
        Group(sessionId).SendAsync("MessageReceived", sessionId, message, ct);

    public Task SessionEndedAsync(Guid sessionId, CancellationToken ct)
    {
        registry.RemoveSession(sessionId);
        return Group(sessionId).SendAsync("SessionEnded", sessionId, ct);
    }

    private IClientProxy Group(Guid sessionId) => hubContext.Clients.Group(LiveSessionHub.GroupName(sessionId));
}
