using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Dto;

namespace LiveLearn.Ordering.Application.Commands;


// Sent by the purchase saga on PaymentSucceeded (O8). Returns the lines the saga sends EnrollStudent for.
public sealed record MarkOrderPaidCommand(Guid OrderId) : ICommand<IReadOnlyList<PaidOrderLineDto>>;
