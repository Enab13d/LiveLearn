using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Application.Commands;


// Run by the CancelOrder step consumer when payment expires, is rejected or times out (O8); puts the courses
// back in the cart (O7). Returns the order's student for the saga's OrderCancelled.
public sealed record CancelOrderCommand(Guid OrderId) : ICommand<Guid>;
