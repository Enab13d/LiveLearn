namespace LiveLearn.Contracts.Catalog;


public sealed record CoursePriceChangedEvent(Guid CourseId, decimal NewPrice, long PriceVersion);
