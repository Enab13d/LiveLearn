using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Application.Repositories;
using LiveLearn.Ordering.Application.Services;
using LiveLearn.Ordering.Domain.Common;
using LiveLearn.Ordering.Domain.Entities;
using LiveLearn.Ordering.Domain.Enums;
using LiveLearn.Ordering.Domain.Errors;
using Microsoft.Extensions.Logging;

namespace LiveLearn.Ordering.Application.Commands;


internal sealed class CancelOrderCommandHandler(
    IOrderRepository orderRepository,
    IUnitOfWork unitOfWork,
    PurchaseFactsReader purchaseFactsReader,
    ICartStore cartStore,
    TimeProvider timeProvider,
    ILogger<CancelOrderCommandHandler> logger) : ICommandHandler<CancelOrderCommand, Guid>
{
    public async Task<Result<Guid>> Handle(CancelOrderCommand request, CancellationToken ct)
    {
        var order = await orderRepository.GetByIdAsync(request.OrderId, ct);
        if (order is null) return Result<Guid>.Failure(OrderErrors.NotFound);

        // A redelivery finds the order already Cancelled: Cancel is a no-op and the cart restore runs again
        // (items already in the cart are skipped). A Paid order stays Paid and keeps its courses out of the cart.
        order.Cancel();
        if (order.Status != OrderStatus.Cancelled) return Result<Guid>.Failure(OrderErrors.NotCancelled);

        await unitOfWork.CommitAsync(ct);

        // Best effort: losing a cart is acceptable, so a Redis failure is only logged (O7).
        try
        {
            await RestoreCartAsync(order, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "Could not restore the items of cancelled order {OrderId} to the cart of student {StudentId}",
                order.Id, order.StudentId);
        }

        return Result<Guid>.Success(order.StudentId);
    }

    // Re-adds every course that still passes the O4 rules, at the current price; the rest are dropped (O7).
    private async Task RestoreCartAsync(Order order, CancellationToken ct)
    {
        var facts = await purchaseFactsReader.ReadAsync(order.StudentId, order.Lines.Select(l => l.CourseId).ToList(), ct);
        var now = timeProvider.GetUtcNow();

        foreach (var line in order.Lines)
        {
            // Under the saga's outbox transaction the read side still sees this order's lines as Pending,
            // so the order doesn't count as its own pending order.
            var courseFacts = facts[line.CourseId];
            if (courseFacts.PendingOrderId == order.Id) courseFacts = courseFacts with { PendingOrderId = null };

            if (!PurchaseRules.Evaluate(courseFacts, order.StudentId).IsAvailable) continue;

            // Available guarantees a price.
            var item = new CartItem(line.CourseId, now, courseFacts.Course!.Price!.Value);

            // The store enforces the size limit; once the cart is full, nothing more fits.
            if (await cartStore.AddAsync(order.StudentId, item, ct) == CartAddResult.CartFull) return;
        }
    }
}
