using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.DomainEvents;


// Carries what the ledger records for the sale, so its handler needs no reload during the commit (D13).
public sealed record OrderPaymentPaidDomainEvent(Guid OrderPaymentId, Guid OrderId, Money Total, Money Fee, IReadOnlyCollection<PaidLine> Lines, DateTimeOffset PaidAt, DateTimeOffset RefundWindowEndsAt) : IDomainEvent;
