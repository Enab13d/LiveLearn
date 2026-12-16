using LiveLearn.BuildingBlocks;

namespace LiveLearn.Streaming.Application.Commands;


// Sent by VideoProgressHub before it adds the connection to the video's group. The ticket comes from Catalog,
// which issues it only to the course owner.
public sealed record JoinVideoProgressCommand(Guid VideoId, string Ticket, Guid UserId) : ICommand;
