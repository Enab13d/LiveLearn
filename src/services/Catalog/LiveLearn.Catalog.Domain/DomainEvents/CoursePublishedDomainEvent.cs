using LiveLearn.BuildingBlocks;

namespace LiveLearn.Catalog.Domain.DomainEvents;

public sealed record CoursePublishedDomainEvent(
    Guid CourseId,
    Guid TutorId,
    string Title,
    decimal Price,
    long PriceVersion,
    long Revision,
    IReadOnlyList<Guid> LectureIds,
    IReadOnlyList<Guid> TaskIds,
    DateTimeOffset PublishedAt) : IDomainEvent;
