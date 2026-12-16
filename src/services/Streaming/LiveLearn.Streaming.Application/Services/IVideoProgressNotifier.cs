namespace LiveLearn.Streaming.Application.Services;


// Pushes a video's transcoding updates to the clients following it on this instance.
public interface IVideoProgressNotifier
{
    Task ProgressAsync(Guid videoId, int percent, CancellationToken ct);

    Task ReadyAsync(Guid videoId, CancellationToken ct);

    Task FailedAsync(Guid videoId, CancellationToken ct);
}
