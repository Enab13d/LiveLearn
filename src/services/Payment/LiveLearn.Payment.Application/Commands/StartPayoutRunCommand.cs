using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Domain.Common;

namespace LiveLearn.Payment.Application.Commands;


// Sent by the monthly payout job for the month just ended (D11, D14).
public sealed record StartPayoutRunCommand(PayoutPeriod Period) : ICommand;
