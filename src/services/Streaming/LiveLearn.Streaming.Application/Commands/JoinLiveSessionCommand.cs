using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Application.Dto;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by LiveSessionHub before it adds the connection to the session's group; returns the chat history. The ticket
// comes from Catalog's live watch-ticket endpoint.
public sealed record JoinLiveSessionCommand(Guid SessionId, string WatchTicket, Guid UserId) : ICommand<IReadOnlyList<ChatMessageDto>>;
