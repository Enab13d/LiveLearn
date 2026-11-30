using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Enums;

namespace LiveLearn.Payment.Domain.DomainEvents;


public sealed record PayoutAccountStatusChangedDomainEvent(Guid PayoutAccountId, Guid TutorId, PayoutAccountStatus Status, DateTimeOffset ChangedAt) : IDomainEvent;
