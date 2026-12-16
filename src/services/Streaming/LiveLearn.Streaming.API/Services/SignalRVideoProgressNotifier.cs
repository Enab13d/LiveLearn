using LiveLearn.Streaming.API.Hubs;
using LiveLearn.Streaming.Application.Services;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Streaming.API.Services;


internal sealed class SignalRVideoProgressNotifier(IHubContext<VideoProgressHub> hubContext) : IVideoProgressNotifier
{
    public Task ProgressAsync(Guid videoId, int percent, CancellationToken ct) =>
        Group(videoId).SendAsync("Progress", videoId, percent, ct);

    public Task ReadyAsync(Guid videoId, CancellationToken ct) =>
        Group(videoId).SendAsync("Ready", videoId, ct);

    public Task FailedAsync(Guid videoId, CancellationToken ct) =>
        Group(videoId).SendAsync("Failed", videoId, ct);

    private IClientProxy Group(Guid videoId) => hubContext.Clients.Group(VideoProgressHub.GroupName(videoId));
}
