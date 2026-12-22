namespace LiveLearn.Streaming.Application.Services;


// Where OBS publishes a session and where the browser plays it (MediaMTX, path live/{sessionId}).
public interface ILiveStreamUrls
{
    string RtmpServerUrl { get; }

    string GetPlaybackUrl(Guid sessionId);
}
