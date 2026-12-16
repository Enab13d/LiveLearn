using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Domain.Errors;


public static class VideoErrors
{
    private static readonly string _prefix = nameof(VideoErrors);

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Video was not found");

    // Invalid, expired, for another video or issued to another user.
    public static Error InvalidWatchTicket => Error.Forbidden($"{_prefix}.InvalidWatchTicket", "The watch ticket is not valid for this video");

    // Invalid, expired, for another video or issued to another user.
    public static Error InvalidProgressTicket => Error.Forbidden($"{_prefix}.InvalidProgressTicket", "The progress ticket is not valid for this video");

    public static Error NotReady => Error.Conflict($"{_prefix}.NotReady", "The video is not ready for streaming");
}
