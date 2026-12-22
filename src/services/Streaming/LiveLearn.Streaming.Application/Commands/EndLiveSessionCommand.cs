using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


public sealed record EndLiveSessionCommand(Guid SessionId) : ICommand;
