using LiveLearn.BuildingBlocks;

namespace LiveLearn.Payment.Application.Commands;


// Sent by IssueLineRefundConsumer once the refund request is committed (D14).
public sealed record IssueLineRefundCommand(Guid OrderId, Guid OrderLineId) : ICommand;
