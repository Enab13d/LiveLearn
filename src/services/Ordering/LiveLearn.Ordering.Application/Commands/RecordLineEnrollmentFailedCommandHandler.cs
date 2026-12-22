using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Dto;
using LiveLearn.Ordering.Application.Repositories;
using LiveLearn.Ordering.Domain.Enums;
using LiveLearn.Ordering.Domain.Errors;

namespace LiveLearn.Ordering.Application.Commands;


internal sealed class RecordLineEnrollmentFailedCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<RecordLineEnrollmentFailedCommand, LineOutcomeDto>
{
    public async Task<Result<LineOutcomeDto>> Handle(RecordLineEnrollmentFailedCommand request, CancellationToken ct)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, ct);
        if (order is null) return Result<LineOutcomeDto>.Failure(OrderErrors.NotFound);

        // A redelivered reply is a no-op in the aggregate; it answers with the order's current settled state.
        var result = order.MarkLineEnrollmentFailed(request.OrderLineId);
        if (!result.IsSuccess) return Result<LineOutcomeDto>.Failure(result.Errors);

        await unitOfWork.CommitAsync(ct);

        return Result<LineOutcomeDto>.Success(new LineOutcomeDto(order.StudentId, order.Status == OrderStatus.Settled));
    }
}
