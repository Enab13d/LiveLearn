using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Dto;

namespace LiveLearn.Ordering.Application.Commands;


// Run by the RecordLineEnrolled step consumer on the saga's behalf (O8). Returns the student and whether the order is now Settled.
public sealed record RecordLineEnrolledCommand(Guid OrderId, Guid OrderLineId) : ICommand<LineOutcomeDto>;
