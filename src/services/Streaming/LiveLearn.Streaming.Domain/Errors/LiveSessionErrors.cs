using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.Entities;

namespace LiveLearn.Streaming.Domain.Errors;

public static class LiveSessionErrors
{
    private static readonly string _prefix = nameof(LiveSessionErrors);

    public static Error NotFound => Error.NotFound($"{_prefix}.NotFound", "Live session was not found");

    // Invalid, expired or issued to another user.
    public static Error InvalidHostTicket => Error.Forbidden($"{_prefix}.InvalidHostTicket", "The host ticket is not valid");

    // Invalid, expired, for another course or issued to another user.
    public static Error InvalidWatchTicket => Error.Forbidden($"{_prefix}.InvalidWatchTicket", "The watch ticket is not valid for this course");

    public static Error NotHost => Error.Forbidden($"{_prefix}.NotHost", "Only the host may end the live session");

    public static Error AlreadyLive => Error.Conflict($"{_prefix}.AlreadyLive", "The course already has a live session");

    // The one answer MediaMTX gets for a refused publish or read, so it never learns which check failed.
    public static Error MediaUnauthorized => Error.Unauthorized($"{_prefix}.MediaUnauthorized", "Not allowed to publish or read this stream");

    public static Error NotLive => Error.Conflict($"{_prefix}.NotLive", "The live session has ended");

    public static Error InvalidMessageContent => Error.Validation(
        $"{_prefix}.InvalidMessageContent",
        $"A chat message must be 1 to {LiveSession.MaxMessageLength} characters long");
}
