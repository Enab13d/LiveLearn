namespace LiveLearn.Streaming.Domain.Enums;

public enum VideoStatus
{
    // Raw upload received; transcoding queued or running.
    Processing,
    // HLS renditions and master playlist are in storage; the video can be streamed.
    Ready,
    // Transcoding failed; Catalog lets the owner upload again with a new VideoId.
    Failed
}
