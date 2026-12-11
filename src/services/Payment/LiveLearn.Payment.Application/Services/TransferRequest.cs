using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Services;


// PayoutRunId / PayoutRunItemId go onto the transfer, so it can be traced back to its run (C1) and found by
// the item after the idempotency key expired (D11).
public sealed record TransferRequest(string DestinationAccountId, Money Amount, Guid PayoutRunId, Guid PayoutRunItemId);
