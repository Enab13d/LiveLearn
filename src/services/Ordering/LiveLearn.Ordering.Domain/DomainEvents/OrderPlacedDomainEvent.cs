using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Domain.DomainEvents;


public sealed record OrderPlacedDomainEvent(
    Guid OrderId,
    Guid StudentId,
    DateTimeOffset PlacedAt,
    IReadOnlyList<PlacedOrderLine> Lines) : IDomainEvent;

public sealed record PlacedOrderLine(Guid OrderLineId, Guid CourseId, Guid TutorId, string CourseTitle, decimal Price);
