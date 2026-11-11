using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Application.Commands;


internal sealed class SyncRefundStatusCommandHandler(
    IRefundGateway refundGateway,
    IOrderPaymentRepository orderPaymentRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<SyncRefundStatusCommandHandler> logger) : ICommandHandler<SyncRefundStatusCommand>
{
    public async Task<Result> Handle(SyncRefundStatusCommand request, CancellationToken ct)
    {
        // The webhook carries no trace context; OrderId / OrderLineId come from the refund's metadata (C1).
        var refund = await refundGateway.GetRefundAsync(request.RefundId, ct);
        if (!refund.IsSuccess)
            return Result.Failure(refund.Errors);

        // Not settled yet; a later webhook reports the outcome.
        if (refund.Value.Status == RefundStatus.Pending)
            return Result.Success();

        var payment = await orderPaymentRepository.GetByOrderIdAsync(refund.Value.OrderId, ct);
        if (payment is null)
            return Result.Failure(OrderPaymentErrors.NotFound);

        var now = timeProvider.GetUtcNow();
        Result result;

        // Redelivered or out-of-order statuses are no-ops in the aggregate.
        if (refund.Value.Status == RefundStatus.Succeeded)
        {
            result = payment.MarkLineRefunded(refund.Value.OrderLineId, request.RefundId, now);
        }
        else
        {
            // Failed or canceled: final for the line, support returns the money by other means (D6).
            logger.LogError(
                "ALERT: refund {RefundId} of order {OrderId} line {OrderLineId} is {Status}",
                request.RefundId, refund.Value.OrderId, refund.Value.OrderLineId, refund.Value.Status);
            result = payment.MarkLineRefundFailed(refund.Value.OrderLineId, now);
        }

        if (!result.IsSuccess)
            return result;

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
