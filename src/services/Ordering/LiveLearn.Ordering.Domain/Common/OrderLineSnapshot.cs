namespace LiveLearn.Ordering.Domain.Common;

// A course as taken from the projection at placement: owner and price are frozen into the order line.
// CourseTitle is not stored; it only travels in OrderPlaced so the saga can name the Checkout line item (O8).
public sealed record OrderLineSnapshot(Guid CourseId, Guid TutorId, decimal Price, string CourseTitle);
