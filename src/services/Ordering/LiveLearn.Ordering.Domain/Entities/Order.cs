using LiveLearn.BuildingBlocks;
using LiveLearn.Ordering.Domain.Common;
using LiveLearn.Ordering.Domain.DomainEvents;
using LiveLearn.Ordering.Domain.Enums;
using LiveLearn.Ordering.Domain.Errors;

namespace LiveLearn.Ordering.Domain.Entities;


public sealed class Order : AggregateRoot<Guid>
{
    public Guid StudentId { get; private set; }

    public DateTimeOffset PlacedAt { get; private set; }

    public OrderStatus Status { get; private set; }

    public decimal Total { get; private set; }

    // Optimistic concurrency token for the whole aggregate: every state change, including one that touches
    // only a line, bumps it, so concurrent changes to different lines of one order conflict instead of
    // each committing against a stale view of the other lines (and the order never reaching Settled).
    public long Version { get; private set; }

    private readonly List<OrderLine> _lines = [];

    public IReadOnlyCollection<OrderLine> Lines => _lines.AsReadOnly();

    private Order() { }


    // The placement handler re-validates the cart and rejects an empty order (O5), so lines is never empty here.
    public static Order Create(Guid id, Guid studentId, DateTimeOffset placedAt, IReadOnlyCollection<OrderLineSnapshot> lines)
    {
        Order order = new()
        {
            Id = id,
            StudentId = studentId,
            PlacedAt = placedAt,
            Status = OrderStatus.AwaitingPayment,
            Total = lines.Sum(e => e.Price),
        };

        var placed = lines.Select(e => (Line: OrderLine.Create(id, studentId, e), e.CourseTitle)).ToList();
        order._lines.AddRange(placed.Select(e => e.Line));

        order.RaiseDomainEvent(new OrderPlacedDomainEvent(id, studentId, placedAt, placed
            .Select(e => new PlacedOrderLine(e.Line.Id, e.Line.CourseId, e.Line.TutorId, e.CourseTitle, e.Line.Price))
            .ToList()));

        return order;
    }

    public void MarkPaid()
    {
        if (Status != OrderStatus.AwaitingPayment) return;

        Status = OrderStatus.Paid;
        Version++;
    }

    // Students can't cancel; an unpaid order ends by payment expiry or rejection (O6).
    public void Cancel()
    {
        if (Status != OrderStatus.AwaitingPayment) return;

        Status = OrderStatus.Cancelled;
        foreach (var line in _lines) line.Cancel();
        Version++;
    }

    // Raises OrderLineEnrolledDomainEvent only on the Pending → Enrolled transition (D6).
    public Result<bool> MarkLineEnrolled(Guid lineId) => ChangeLine(lineId, e =>
    {
        if (e.MarkEnrolled()) RaiseDomainEvent(new OrderLineEnrolledDomainEvent(Id, e.Id));
    });

    // Final at once: the saga requests the line's refund in the same step.
    public Result<bool> MarkLineEnrollmentFailed(Guid lineId) => ChangeLine(lineId, e => e.MarkEnrollmentFailed());

    public Result<bool> MarkLineRefunded(Guid lineId) => ChangeLine(lineId, e => e.MarkRefunded());

    // Stripe couldn't return the money; access stays revoked if the refund was confirmed, and support settles it by other means.
    public Result<bool> MarkLineRefundFailed(Guid lineId) => ChangeLine(lineId, e => e.MarkRefundFailed());

    // Returns whether every line is final; a paid order with all lines final becomes Settled.
    private Result<bool> ChangeLine(Guid lineId, Action<OrderLine> change)
    {
        var line = _lines.FirstOrDefault(e => e.Id == lineId);
        if (line is null) return Result<bool>.Failure(OrderErrors.LineNotFound);

        var (lineStatus, orderStatus) = (line.Status, Status);
        change(line);

        var allFinal = _lines.All(e => e.IsFinal);
        if (allFinal && Status == OrderStatus.Paid) Status = OrderStatus.Settled;

        // A redelivered no-op leaves Version alone, so it doesn't conflict with a real concurrent change.
        if (line.Status != lineStatus || Status != orderStatus) Version++;

        return allFinal;
    }
}
