using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;
using LiveLearn.Payment.Application.Queries;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Errors;
using LiveLearn.Payment.Infrastructure.Contexts;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Queries.Handlers;


internal sealed class GetOrderPaymentQueryHandler(ICurrentUser currentUser, ReadDbContext dbContext) : IQueryHandler<GetOrderPaymentQuery, OrderPaymentDto>
{
    public async Task<Result<OrderPaymentDto>> Handle(GetOrderPaymentQuery request, CancellationToken ct)
    {
        var payment = await dbContext.OrderPayments
            .Where(e => e.OrderId == request.OrderId && e.StudentId == currentUser.UserId)
            .Select(e => new OrderPaymentDto(
                e.OrderId,
                e.Status,
                e.RefundWindowEndsAt,
                e.Lines.Select(l => new OrderPaymentLineDto(l.OrderLineId, l.Status, l.IsEnrolled)).ToList()
            ))
            .FirstOrDefaultAsync(ct);

        return payment is null ? Result<OrderPaymentDto>.Failure(OrderPaymentErrors.NotFound) : payment;
    }
}
