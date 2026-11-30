using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Dto;

namespace LiveLearn.Ordering.Application.Commands;


// Run by the RecordLineEnrollmentFailed step consumer on the saga's behalf (O8); the saga requests the line's
// refund in the same step. Returns the student and whether the order is now Settled.
public sealed record RecordLineEnrollmentFailedCommand(Guid OrderId, Guid OrderLineId) : ICommand<LineOutcomeDto>;
