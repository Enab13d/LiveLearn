using LiveLearn.BuildingBlocks;

namespace LiveLearn.Catalog.Domain.DomainEvents;


public sealed record CourseTitleChangedDomainEvent(Guid CourseId, string Title) : IDomainEvent;
