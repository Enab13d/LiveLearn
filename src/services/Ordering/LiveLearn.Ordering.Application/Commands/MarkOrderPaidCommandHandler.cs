using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Dto;
using LiveLearn.Ordering.Application.Repositories;
using LiveLearn.Ordering.Domain.Enums;
using LiveLearn.Ordering.Domain.Errors;

namespace LiveLearn.Ordering.Application.Commands;


internal sealed class MarkOrderPaidCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork) : ICommandHandler<MarkOrderPaidCommand, IReadOnlyList<PaidOrderLineDto>>
{
    public async Task<Result<IReadOnlyList<PaidOrderLineDto>>> Handle(MarkOrderPaidCommand request, CancellationToken ct)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, ct);
        if (order is null) return Result<IReadOnlyList<PaidOrderLineDto>>.Failure(OrderErrors.NotFound);

        // A redelivered PaymentSucceeded finds the order already Paid: MarkPaid is a no-op and the same lines
        // are returned. A Cancelled order stays Cancelled, so it gets no enrollments.
        order.MarkPaid();
        if (order.Status != OrderStatus.Paid) return Result<IReadOnlyList<PaidOrderLineDto>>.Failure(OrderErrors.NotPaid);

        await unitOfWork.CommitAsync(ct);

        IReadOnlyList<PaidOrderLineDto> lines = order.Lines
            .Select(l => new PaidOrderLineDto(l.Id, l.StudentId, l.CourseId))
            .ToList();

        return Result<IReadOnlyList<PaidOrderLineDto>>.Success(lines);
    }
}
