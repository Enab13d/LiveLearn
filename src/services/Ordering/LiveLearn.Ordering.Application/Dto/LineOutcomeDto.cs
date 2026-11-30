namespace LiveLearn.Ordering.Application.Dto;


// Result of recording a line's enrollment outcome: the order's student and whether the order is now Settled (O8).
public sealed record LineOutcomeDto(Guid StudentId, bool IsSettled);
