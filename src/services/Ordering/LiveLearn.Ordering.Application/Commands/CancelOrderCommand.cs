using LiveLearn.BuildingBlocks;

namespace LiveLearn.Ordering.Application.Commands;


// Sent by the purchase saga when payment expires, is rejected or times out (O8); puts the courses back in the cart (O7).
public sealed record CancelOrderCommand(Guid OrderId) : ICommand;
