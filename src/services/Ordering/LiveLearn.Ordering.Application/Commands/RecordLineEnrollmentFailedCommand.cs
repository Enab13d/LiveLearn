using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Application.Commands;


// Sent by the purchase saga on EnrollmentFailedEvent (O8); the saga requests the line's refund in the same step.
// Returns whether the order is now Settled.
public sealed record RecordLineEnrollmentFailedCommand(Guid OrderId, Guid OrderLineId) : ICommand<bool>;
