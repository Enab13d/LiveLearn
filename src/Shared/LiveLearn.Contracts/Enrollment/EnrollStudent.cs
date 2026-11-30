namespace LiveLearn.Contracts.Enrollment;

// Command published by the Ordering saga, consumed only by Enrollment, for one paid order line.
public sealed record EnrollStudent(
    Guid OrderId,
    Guid OrderLineId,
    Guid StudentId,
    Guid CourseId
);
