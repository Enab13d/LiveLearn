using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Repositories;
using LiveLearn.Payment.Application.Services;
using LiveLearn.Payment.Domain.Enums;
using LiveLearn.Payment.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Payment.Application.Commands;


internal sealed class IssueLineRefundCommandHandler(
    IOrderPaymentRepository orderPaymentRepository,
    IRefundGateway refundGateway,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider,
    ILogger<IssueLineRefundCommandHandler> logger) : ICommandHandler<IssueLineRefundCommand>
{
    public async Task<Result> Handle(IssueLineRefundCommand request, CancellationToken ct)
    {
        var payment = await orderPaymentRepository.GetByOrderIdAsync(request.OrderId, ct);
        if (payment is null)
            return Result.Failure(OrderPaymentErrors.NotFound);

        var line = payment.Lines.FirstOrDefault(e => e.OrderLineId == request.OrderLineId);
        if (line is null)
            return Result.Failure(OrderPaymentErrors.LineNotFound);

        // Redelivery after the refund's outcome already arrived.
        if (line.Status != OrderPaymentLineStatus.RefundRequested)
            return Result.Success();

        // A line in RefundRequested was paid, so the charge exists.
        var refundRequest = new RefundRequest(payment.ChargeId!, line.Price, payment.OrderId, line.OrderLineId);

        // Idempotency key OrderLineId: a retry after a lost response gets the same refund back (D14). Its
        // outcome arrives through the refund webhooks (SyncRefundStatusCommand).
        var refund = await refundGateway.CreateRefundAsync(refundRequest, line.OrderLineId.ToString(), ct);
        if (refund.IsSuccess)
            return Result.Success();

        // A permanent rejection is an outcome, not a fault: the line's refund fails for good (D6), and the
        // domain event tells Ordering and the ledger.
        logger.LogError(
            "ALERT: refund of order {OrderId} line {OrderLineId} rejected by the payment provider: {@Errors}",
            payment.OrderId, line.OrderLineId, refund.Errors);

        var result = payment.MarkLineRefundFailed(line.OrderLineId, timeProvider.GetUtcNow());
        if (!result.IsSuccess)
            return result;

        await unitOfWork.CommitAsync(ct);

        return Result.Success();
    }
}
