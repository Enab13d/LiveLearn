using LiveLearn.BuildingBlocks;
using LiveLearn.Payment.Application.Dto;

namespace LiveLearn.Payment.Application.Queries;


// The caller's own payout account as a tutor; NotStarted when onboarding was never started (D3).
public sealed record GetMyPayoutAccountQuery : IQuery<PayoutAccountDto>;
