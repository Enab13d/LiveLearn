namespace LiveLearn.Streaming.Application.Messages;

// Streaming-internal: the share of a video transcoded so far, fanned out to every instance's SignalR clients.
// Fleeting, so published straight to the broker rather than through the outbox (see TranscodingWorker).
public sealed record VideoTranscodingProgressed(Guid VideoId, int Percent);
