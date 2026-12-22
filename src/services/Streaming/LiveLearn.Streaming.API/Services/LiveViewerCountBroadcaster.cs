using LiveLearn.Streaming.API.Hubs;
using Microsoft.AspNetCore.SignalR;

namespace LiveLearn.Streaming.API.Services;


// Every few seconds pushes ViewerCountUpdated to the viewers on this instance of each session joined here.
internal sealed class LiveViewerCountBroadcaster(
    LiveViewerRegistry registry,
    IHubContext<LiveSessionHub> hubContext,
    TimeProvider timeProvider,
    ILogger<LiveViewerCountBroadcaster> logger) : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Interval, timeProvider);

        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            foreach (var (sessionId, count) in registry.CountViewers())
            {
                try
                {
                    await hubContext.Clients.Group(LiveSessionHub.GroupName(sessionId))
                        .SendAsync("ViewerCountUpdated", sessionId, count, stoppingToken);
                }
                // A failed push only skips one tick for one session; the next tick sends the count again.
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    logger.LogWarning(ex, "Pushing the viewer count of live session {SessionId} failed", sessionId);
                }
            }
        }
    }
}
