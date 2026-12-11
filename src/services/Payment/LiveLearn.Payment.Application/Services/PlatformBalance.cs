using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Services;


// Pending is money still settling (recent charges); it can't be transferred or paid out yet.
public sealed record PlatformBalance(Money Available, Money Pending);
