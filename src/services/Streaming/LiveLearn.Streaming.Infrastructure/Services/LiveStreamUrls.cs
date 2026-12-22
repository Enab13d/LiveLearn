using LiveLearn.Streaming.Application.Services;
using LiveLearn.Streaming.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LiveLearn.Streaming.Infrastructure.Services;


internal sealed class LiveStreamUrls(IOptions<LiveStreamOptions> options) : ILiveStreamUrls
{
    public string RtmpServerUrl => options.Value.RtmpServerUrl;

    public string GetPlaybackUrl(Guid sessionId) => $"{options.Value.HlsBaseUrl}/{sessionId}/index.m3u8";
}
