using System.Threading.Channels;
using LiveLearn.Streaming.Application.Services;

namespace LiveLearn.Streaming.Infrastructure.Transcoding;


// Lost on restart; TranscodingWorker re-queues every Processing video when it starts.
internal sealed class InMemoryTranscodeQueue : ITranscodeQueue
{
    private readonly Channel<Guid> _channel = Channel.CreateUnbounded<Guid>(new UnboundedChannelOptions { SingleReader = true });

    public ValueTask EnqueueAsync(Guid videoId, CancellationToken ct = default) => _channel.Writer.WriteAsync(videoId, ct);

    public ValueTask<Guid> DequeueAsync(CancellationToken ct = default) => _channel.Reader.ReadAsync(ct);
}
