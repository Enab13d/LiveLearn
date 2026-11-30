using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Dto;

namespace LiveLearn.Ordering.Application.Commands;


// Run by the MarkOrderPaid step consumer (O8). Returns the lines the saga publishes EnrollStudent for.
public sealed record MarkOrderPaidCommand(Guid OrderId) : ICommand<IReadOnlyList<PaidOrderLineDto>>;
