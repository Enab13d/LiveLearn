using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;

namespace LiveLearn.Payment.Application.Queries;


// The orders page's refund facts (Ordering doesn't know PaidAt); own payment only, another student's
// returns not found.
public sealed record GetOrderPaymentQuery(Guid OrderId) : IQuery<OrderPaymentDto>;
