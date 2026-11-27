namespace LiveLearn.Contracts.Catalog;


public sealed record CourseTitleChangedEvent(Guid CourseId, string Title, DateTimeOffset OccurredOn);
