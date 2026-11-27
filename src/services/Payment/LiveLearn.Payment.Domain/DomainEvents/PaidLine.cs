using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Domain.DomainEvents;


public sealed record PaidLine(Guid OrderLineId, Guid TutorId, Money Price, decimal TutorShareRate);
