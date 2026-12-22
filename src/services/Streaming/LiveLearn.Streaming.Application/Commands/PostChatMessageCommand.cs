using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by LiveSessionHub for a connection that has joined the session; SenderName comes from the access token.
public sealed record PostChatMessageCommand(Guid SessionId, Guid SenderId, string SenderName, string Content) : ICommand;
