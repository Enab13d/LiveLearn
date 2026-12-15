using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by TranscodeVideoConsumer once the video is committed.
public sealed record QueueTranscodingCommand(Guid VideoId) : ICommand;
