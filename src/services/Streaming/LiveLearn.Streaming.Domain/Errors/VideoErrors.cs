using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.Errors;


public static class VideoErrors
{
    private static readonly string _prefix = nameof(VideoErrors);

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Video was not found");

    public static Error NotReady => Error.Conflict($"{_prefix}.NotReady", "The video is not ready for streaming");
}
