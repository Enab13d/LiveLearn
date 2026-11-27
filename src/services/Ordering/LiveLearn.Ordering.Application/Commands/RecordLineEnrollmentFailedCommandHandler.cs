using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Repositories;
using LiveLearn.Ordering.Domain.Enums;
using LiveLearn.Ordering.Domain.Errors;

namespace LiveLearn.Ordering.Application.Commands;


internal sealed class RecordLineEnrollmentFailedCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RecordLineEnrollmentFailedCommand, bool>
{
    public async Task<Result<bool>> Handle(RecordLineEnrollmentFailedCommand request, CancellationToken ct)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, ct);
        if (order is null) return Result<bool>.Failure(OrderErrors.NotFound);

        // A redelivered reply is a no-op in the aggregate and returns the same answer.
        var result = order.MarkLineEnrollmentFailed(request.OrderLineId);
        if (!result.IsSuccess) return Result<bool>.Failure(result.Errors);

        await unitOfWork.CommitAsync(ct);

        return Result<bool>.Success(order.Status == OrderStatus.Settled);
    }
}
