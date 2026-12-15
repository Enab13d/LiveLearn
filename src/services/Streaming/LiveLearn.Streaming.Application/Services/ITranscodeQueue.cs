namespace LiveLearn.Streaming.Application.Services;


// Jobs are video IDs; the worker loads the video itself.
public interface ITranscodeQueue
{
    ValueTask EnqueueAsync(Guid videoId, CancellationToken ct = default);

    ValueTask<Guid> DequeueAsync(CancellationToken ct = default);
}
