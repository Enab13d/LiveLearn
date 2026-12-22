using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.Entities;

namespace LiveLearn.Streaming.Domain.Errors;

public static class LiveSessionErrors
{
    private static readonly string _prefix = nameof(LiveSessionErrors);

    public static Error NotLive => Error.Conflict($"{_prefix}.NotLive", "The live session has ended");

    public static Error InvalidMessageContent => Error.Validation(
        $"{_prefix}.InvalidMessageContent",
        $"A chat message must be 1 to {LiveSession.MaxMessageLength} characters long");
}
