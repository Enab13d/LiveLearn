namespace LiveLearn.Payment.Domain.Common;

// One paid order line split into the tutor and platform shares (D5), as posted by a Sale entry.
public sealed record SaleLineShares(Guid OrderLineId, Guid TutorId, Money TutorShare, Money PlatformShare);
