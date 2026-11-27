using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Application.Commands;


// Sent by the purchase saga on StudentEnrolled (O8). Returns whether the order is now Settled.
public sealed record RecordLineEnrolledCommand(Guid OrderId, Guid OrderLineId) : ICommand<bool>;
