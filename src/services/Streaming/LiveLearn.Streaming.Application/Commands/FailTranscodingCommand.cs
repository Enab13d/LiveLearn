using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by the transcoding worker when a video cannot be transcoded.
public sealed record FailTranscodingCommand(Guid VideoId) : ICommand;
