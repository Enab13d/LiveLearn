namespace LiveLearn.Ordering.Application.Dto;


// One line of a paid order, as the saga needs it for EnrollStudent (O8).
public sealed record PaidOrderLineDto(
    Guid OrderLineId,
    Guid StudentId,
    Guid CourseId
);
