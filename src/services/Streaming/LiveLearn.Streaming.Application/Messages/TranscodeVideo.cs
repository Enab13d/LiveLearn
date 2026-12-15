namespace LiveLearn.Streaming.Application.Messages;

// Streaming-internal: queues the transcoding after the video is committed, never inside its transaction
// (the in-memory queue's worker can't see an uncommitted video). Published through the outbox with the new video.
public sealed record TranscodeVideo(Guid VideoId);
