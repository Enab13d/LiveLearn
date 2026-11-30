using LiveLearn.Ordering.Domain.Enums;

namespace LiveLearn.Ordering.Domain.Common;

// A course as Ordering's projection knows it. OwnerId, Price and Title stay null until Catalog's events arrive.
// Title only names the Checkout line item; the purchase rules ignore it.
public sealed record CourseFacts(Guid CourseId, Guid? OwnerId, decimal? Price, string? Title, CourseStatus Status);
