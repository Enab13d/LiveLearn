using LiveLearn.BuildingBlocks;
using LiveLearn.Streaming.Domain.ValueObjects;

namespace LiveLearn.Streaming.Domain.DomainEvents;

public sealed record ChatMessagePostedDomainEvent(Guid SessionId, ChatMessage Message) : IDomainEvent;
